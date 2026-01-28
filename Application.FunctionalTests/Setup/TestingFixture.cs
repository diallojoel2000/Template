using Microsoft.Extensions.DependencyInjection;
using static Infrastructure.Persistence.InitialiserExtensions;

namespace Application.IntegrationTests.Setup;

// Shared collection fixture that ensures all tests use the same database container
[CollectionDefinition("Database Collection")]
public class DatabaseCollection : ICollectionFixture<TestingFixture>
{
    // This class has no code, and is never created.
    // Its purpose is simply to be the place to apply [CollectionDefinition] and all the ICollectionFixture<> interfaces.
}

// Fixture class that manages the shared database container lifecycle
public class TestingFixture : IAsyncLifetime
{
    private static ITestDatabase _database = null!;
    private static CustomWebApplicationFactory _factory = null!;
    private static IServiceScopeFactory _scopeFactory = null!;
    private static bool _isSeeded = false;
    private static readonly SemaphoreSlim _seedLock = new SemaphoreSlim(1, 1);

    public ITestDatabase Database => _database;
    public CustomWebApplicationFactory Factory => _factory;
    public IServiceScopeFactory ScopeFactory => _scopeFactory;

    public async Task InitializeAsync()
    {
        // Initialize database container once for all tests
        _database = await TestDatabaseFactory.CreateAsync();
        _factory = new CustomWebApplicationFactory(_database.GetConnection());
        _scopeFactory = _factory.Services.GetRequiredService<IServiceScopeFactory>();
        _isSeeded = false;
    }

    public async Task DisposeAsync()
    {
        // Cleanup happens once after all tests complete
        await _factory.DisposeAsync();
        await _database.DisposeAsync();
    }

    public async Task EnsureDatabaseSeededAsync()
    {
        // Seed database only once, thread-safe
        if (!_isSeeded)
        {
            await _seedLock.WaitAsync();
            try
            {
                if (!_isSeeded)
                {
                    using var scope = _scopeFactory.CreateScope();
                    var initialiser = scope.ServiceProvider.GetRequiredService<ApplicationDbContextInitialiser>();
                    await initialiser.SeedAsync();
                    _isSeeded = true;
                }
            }
            finally
            {
                _seedLock.Release();
            }
        }
    }

    public async Task ResetDatabaseAsync()
    {
        try
        {
            await _database.ResetAsync();
            _isSeeded = false;
        }
        catch (Exception)
        {
            // Swallow reset exceptions
        }
    }
}