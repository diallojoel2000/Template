using Domain.Common;
using Domain.Entities;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;


namespace Infrastructure.Persistence;

public static class InitialiserExtensions
{
    public static async Task InitialiseDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();

        var initialiser = scope.ServiceProvider.GetRequiredService<ApplicationDbContextInitialiser>();

        // Set Database:MigrateOnStartup=false when migrations are applied by the deployment pipeline.
        if (app.Configuration.GetValue("Database:MigrateOnStartup", true))
        {
            await initialiser.InitialiseAsync();
        }

        await initialiser.SeedAsync();
    }
    public class ApplicationDbContextInitialiser
    {
        private readonly ILogger<ApplicationDbContextInitialiser> _logger;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IConfiguration _configuration;
        private readonly IHostEnvironment _environment;

        public ApplicationDbContextInitialiser(ILogger<ApplicationDbContextInitialiser> logger, ApplicationDbContext context, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, IConfiguration configuration, IHostEnvironment environment)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _configuration = configuration;
            _environment = environment;
        }

        public async Task InitialiseAsync()
        {
            try
            {
                await _context.Database.MigrateAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while initialising the database.");
                throw;
            }
        }

        public async Task SeedAsync()
        {
            try
            {
                await TrySeedAsync();
            }
            catch (DbUpdateException ex)
            {
                // Another instance seeding at the same time hits the unique indexes; its data is equivalent.
                _logger.LogWarning(ex, "Seeding conflicted with a concurrent seed and was skipped.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while seeding the database.");
                throw;
            }
        }

        public async Task TrySeedAsync()
        {
            string[] permissionNames = ["users.manage", "roles.manage", "users.view", "roles.view"];

            foreach (var name in permissionNames)
            {
                if (!await _roleManager.RoleExistsAsync(name))
                {
                    await _roleManager.CreateAsync(new IdentityRole(name));
                }
            }

            var adminRole = await _context.AppRoles.FirstOrDefaultAsync(r => r.Name == "Administrator");
            if (adminRole == null)
            {
                adminRole = new AppRole { Name = "Administrator" };
                await _context.AppRoles.AddAsync(adminRole);
                await _context.SaveChangesAsync();
            }

            if (!await _context.AppRolePermissions.AnyAsync(p => p.AppRoleId == adminRole.Id))
            {
                var permissionIds = await _roleManager.Roles
                    .Where(r => permissionNames.Contains(r.Name!))
                    .Select(r => r.Id)
                    .ToListAsync();

                await _context.AppRolePermissions.AddRangeAsync(
                    permissionIds.Select(id => new AppRolePermission { AppRoleId = adminRole.Id, PermissionId = id }));
                await _context.SaveChangesAsync();
            }

            await SeedAdministratorAsync(adminRole);
        }

        private async Task SeedAdministratorAsync(AppRole adminRole)
        {
            const string adminUserName = "admin@localhost";
            if (await _userManager.FindByNameAsync(adminUserName) != null)
            {
                return;
            }

            var password = _configuration["Seed:AdminPassword"];
            if (string.IsNullOrEmpty(password) && (_environment.IsDevelopment() || _environment.IsEnvironment("Test")))
            {
                password = "Administrator1!";
            }
            if (string.IsNullOrEmpty(password))
            {
                _logger.LogWarning("Seed:AdminPassword is not configured; the default administrator was not created.");
                return;
            }

            var administrator = new ApplicationUser { FullName = "John Doe", UserName = adminUserName, Email = adminUserName, AppRoleId = adminRole.Id, AppRoleName = adminRole.Name };
            var result = await _userManager.CreateAsync(administrator, password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Could not create the default administrator: {string.Join("; ", result.Errors.Select(e => e.Description))}");
            }
        }

        public void CreateApplicationClasses()
        {
            var baseFolder = "\\GeneratedClasses";
            if (!Directory.Exists(baseFolder))
            {
                Directory.CreateDirectory(baseFolder);
            }
            var appFolder = $"{baseFolder}/Application{DateTime.Now.ToString("yyyyMMddmmss")}";
            Directory.CreateDirectory(appFolder);

            var entityTypes = _context.Model.GetEntityTypes();
            foreach (var entityType in entityTypes)
            {
                var entity = entityType.ClrType;
                if (entity.Name.StartsWith("Identity"))
                {
                    continue;
                }
                var properties = entityType.GetProperties();

                var entityFolder = $"{appFolder}/{entity.Name.Plural()}";
                Directory.CreateDirectory(entityFolder);
                var folderPath = Path.GetFullPath(entityFolder);

                CreateCRUD.CommandCreate(entity, properties, entityFolder);
                foreach (var item in entity.GetProperties())
                {
                    var prop = item.Name;
                }
            }
        }

        public void CreateAllCQRSClasses()
        {
            var baseFolder = Path.Combine(Directory.GetCurrentDirectory(), "GeneratedCQRS");
            if (!Directory.Exists(baseFolder))
            {
                Directory.CreateDirectory(baseFolder);
            }
            var appFolder = Path.Combine(baseFolder, $"Application_{DateTime.Now:yyyyMMdd_HHmmss}");
            Directory.CreateDirectory(appFolder);

            _logger.LogInformation("Starting CQRS generation in folder: {AppFolder}", appFolder);

            var entityTypes = _context.Model.GetEntityTypes();
            foreach (var entityType in entityTypes)
            {
                var entity = entityType.ClrType;

                // Skip Identity entities
                if (entity.Name.StartsWith("Identity") || entity.Name.StartsWith("AspNet"))
                {
                    continue;
                }

                _logger.LogInformation("Generating CQRS for entity: {EntityName}", entity.Name);

                var properties = entityType.GetProperties();

                try
                {
                    CreateCQRS.GenerateAllCQRS(entity, properties, appFolder);
                    _logger.LogInformation("Successfully generated CQRS for {EntityName}", entity.Name);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error generating CQRS for entity {EntityName}", entity.Name);
                    throw;
                }
            }

            _logger.LogInformation("CQRS generation completed successfully in: {AppFolder}", appFolder);
        }
    }
}