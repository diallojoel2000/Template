using Infrastructure.Persistence;
using Microsoft.AspNetCore.HttpOverrides;
using Serilog;
using Serilog.Enrichers.Sensitive;
using System.Net;
using IPNetwork = System.Net.IPNetwork;


Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog((ctx, services, lc) => lc
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithSensitiveDataMasking(options =>
        {
            //Add other secrets here
            options.MaskProperties.Add(MaskProperty.WithDefaults("X-CallerPassword"));
            options.MaskProperties.Add(MaskProperty.WithDefaults("password"));
            options.MaskProperties.Add(MaskProperty.WithDefaults("token"));
            options.MaskProperties.Add(MaskProperty.WithDefaults("refreshToken"));
            options.MaskProperties.Add(MaskProperty.WithDefaults("answer"));
        })
        .WriteTo.Console()
    );

    // Add services to the container.
    builder.Services.AddKeyVaultIfConfigured(builder.Configuration);

    //The arrangement is very important or you gonna learn
    builder.Services.AddInfrastructureServices(builder.Configuration);
    builder.Services.AddApplicationServices();
    builder.Services.AddWebServices();
    builder.Services.BindOptions(builder.Configuration);
    builder.Services.OptionsPostConfiguration();

    // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle


    builder.Services.AddCors(option =>
    {
        var origins = builder.Configuration.GetSection("AllowedCorsOrigin").Get<string[]>();
        option.AddPolicy("AllowAll", builder =>
        {
            builder
            .WithOrigins(origins ?? [""])
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials()
            ;
        });
    });
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

        // Only configured proxies are trusted; otherwise clients could spoof their IP address.
        var section = builder.Configuration.GetSection("ForwardedHeaders");
        var forwardedForHeader = section["ForwardedForHeaderName"];
        if (!string.IsNullOrWhiteSpace(forwardedForHeader))
        {
            options.ForwardedForHeaderName = forwardedForHeader;
        }
        foreach (var proxy in section.GetSection("KnownProxies").Get<string[]>() ?? [])
        {
            options.KnownProxies.Add(IPAddress.Parse(proxy));
        }
        foreach (var network in section.GetSection("KnownNetworks").Get<string[]>() ?? [])
        {
            options.KnownIPNetworks.Add(IPNetwork.Parse(network));
        }
    });
    var app = builder.Build();

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }
    else
    {
        app.UseForwardedHeaders();
        app.UseHsts();

    }
    if (!app.Environment.IsEnvironment("Test"))
    {
        await app.InitialiseDatabaseAsync();
    }
    app.UseHttpsRedirection();
    app.UseCors("AllowAll");
    app.UseHealthChecks("/health");


    app.UseAuthentication();
    app.UseAuthorization();
    app.UseCookiePolicy();

    app.MapControllers();
    Log.Information("Application has started");
    app.Run();

}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
    Environment.ExitCode = 1;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
