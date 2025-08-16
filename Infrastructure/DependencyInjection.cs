using Application.Common.Interfaces;
using Infrastructure.Identity;
using Infrastructure.Interceptors;
using Infrastructure.Persistence;
using Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.Data;
using System.Text;
using static Infrastructure.Persistence.InitialiserExtensions;
using AdoNetCore.AseClient;

namespace Microsoft.Extensions.DependencyInjection;
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>();

        services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>());
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection"),
                   builder => builder.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName));
        });


        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());


        #region Sybase Connection
        var sybaseConnectionString = configuration.GetConnectionString("SybaseConnection");
        if (string.IsNullOrEmpty(sybaseConnectionString))
        {
            throw new ArgumentException("SybaseConnection string is not configured in appsettings.json or environment variables.");
        }

        services.AddScoped<IDbConnection>(_ => new AseConnection(sybaseConnectionString)); 
        #endregion


        services.AddScoped<ApplicationDbContextInitialiser>();
        services.AddAuthentication(option => {
            option.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            option.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            option.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        }).AddJwtBearer(o =>
        {
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = configuration["Jwt:Issuer"],
                ValidAudience = configuration["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"]??"")),
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime =true,
                ValidateIssuerSigningKey =true,
            };
        });

        services.AddAuthorizationBuilder();

        services
            .AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddApiEndpoints();

        services.AddHttpClient<IHttpRequestService, HttpRequestService>();
        services.AddSingleton(TimeProvider.System);
        services.AddTransient<IDateTime, DateTimeService>();
        services.AddTransient<IIdentityService, IdentityService>();
        services.AddTransient<IIdentityRoleServices, IdentityRoleServices>();
        services.AddTransient<IEncryptionService, EncryptionService>();
        
        services.AddTransient<IHttpRequestService, HttpRequestService>();
        services.AddTransient<INinService, NinService>();

        services.AddAuthorization(options =>
             options.AddPolicy("CanPurge", policy => policy.RequireRole("Administrator")));

        return services;
    }
}