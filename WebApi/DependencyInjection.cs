using Application.Common.Interfaces;
using Application.Common.Models;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using WebApi.Filters;
using WebApi.Services;
using FluentValidation;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;


namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddWebServices(this IServiceCollection services)
    {
        services.AddDatabaseDeveloperPageExceptionFilter();

        services.AddScoped<IUser, CurrentUser>();

        services.AddHttpContextAccessor();

        services.AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>();

        services.AddControllers(options =>
        {
            options.Filters.Add<ApiExceptionFilterAttribute>();
        });


        services.AddRazorPages();
        services.Configure<CookiePolicyOptions>(options =>
        {
            options.MinimumSameSitePolicy = SameSiteMode.None;
            options.Secure = CookieSecurePolicy.Always;
            options.HttpOnly = AspNetCore.CookiePolicy.HttpOnlyPolicy.Always;
        });

        // Customise default API behaviour
        services.Configure<ApiBehaviorOptions>(options =>
            options.SuppressModelStateInvalidFilter = true);

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.CustomSchemaIds(type => type.FullName?.Replace("+", "."));
            c.SwaggerDoc("v1", new OpenApiInfo { Title = "WebApi", Version = "v1" });
            c.AddSecurityDefinition("bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "JWT Authorization header using the Bearer scheme.",
                In = ParameterLocation.Header,
                Name = "Authorization",
            });
            c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("bearer", document)] = new List<string>()
            });
        });
        return services;
    }
    public static IServiceCollection AddKeyVaultIfConfigured(this IServiceCollection services, ConfigurationManager configuration)
    {
        //Implementation Here
        return services;
    }

    public static IServiceCollection BindOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtDetail>(configuration.GetSection("Jwt"));
        services.Configure<EmailSettings>(configuration.GetSection("EmailSettings"));

        EncryptionDetails.ClientKey = configuration["EncryptionDetails:ClientKey"] ?? "";
        EncryptionDetails.ClientSalt = configuration["EncryptionDetails:ClientSalt"] ?? "";
        return services;
    }
    public static IServiceCollection OptionsPostConfiguration(this IServiceCollection services)
    {
        services.AddOptionsValidation<JwtDetail, JwtDetailValidator>();
        services.AddOptionsValidation<EmailSettings, EmailSettingsValidator>();

        return services;
    }

    public static IServiceCollection TriggerConfigurationValidation(this IServiceCollection services)
    {
        var sp = services.BuildServiceProvider();
        _ = sp.GetRequiredService<IOptions<JwtDetail>>().Value;
        _ = sp.GetRequiredService<IOptions<EmailSettings>>().Value;

        return services;
    }

    public static IServiceCollection AddOptionsValidation<TOptions, TValidator>(this IServiceCollection services)
    where TOptions : class
    where TValidator : IValidator<TOptions>, new()
    {
        services.PostConfigure<TOptions>(options =>
        {
            var validator = new TValidator();
            var result = validator.Validate(options);
            if (!result.IsValid)
            {
                throw new Exception(result.Errors.FirstOrDefault()?.ErrorMessage);
            }
        });
        return services;
    }
}
