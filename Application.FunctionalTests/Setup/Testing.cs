using Application.Authentication.Commands;
using Application.Common.Interfaces;
using Application.Common.Models;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using static Infrastructure.Persistence.InitialiserExtensions;

namespace Application.IntegrationTests.Setup
{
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

    // Base class for all integration tests
    [Collection("Database Collection")]
    public abstract class Testing
    {
        private readonly TestingFixture _fixture;
        protected static IServiceScopeFactory _scopeFactory = null!;
        protected static HttpClient _client = null!;
        protected static IEncryptionService _encryptionService = null!;
        protected static IApplicationDbContext _context = null!;

        protected Testing(TestingFixture fixture)
        {
            _fixture = fixture;
            _scopeFactory = fixture.ScopeFactory;
            _client = fixture.Factory.CreateClient();
            
            // Create scoped services for this test instance
            var scope = _scopeFactory.CreateScope();
            _encryptionService = scope.ServiceProvider.GetRequiredService<IEncryptionService>();
            _context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        }

        protected async Task ResetState()
        {
            await _fixture.ResetDatabaseAsync();
        }

        protected static async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request)
        {
            using var scope = _scopeFactory.CreateScope();
            var mediator = scope.ServiceProvider.GetRequiredService<ISender>();
            return await mediator.Send(request);
        }

        protected static async Task SendAsync(IBaseRequest request)
        {
            using var scope = _scopeFactory.CreateScope();
            var mediator = scope.ServiceProvider.GetRequiredService<ISender>();
            await mediator.Send(request);
        }
        
        protected async Task<string> GetToken()
        {
            // Ensure database is seeded once before getting token
            await _fixture.EnsureDatabaseSeededAsync();
            
            var request = new ApiRequest
            {
                Method = HttpMethod.Post,
                Data = new LoginCommand
                {
                    Username = _encryptionService.EncryptAes("admin@localhost"),
                    Password = _encryptionService.EncryptAes("Administrator1!")
                },
                Url = $"{_client.BaseAddress}Authentication/Login"
            };
            var response = await new HttpServices(_client).SendAsync(request);
            var jsonString = await response.Content.ReadAsStringAsync();
            var responseDto = JsonConvert.DeserializeObject<ResponseDto>(jsonString);
            var tokenVm = JsonConvert.DeserializeObject<TokenVm>(responseDto!.Result.ToString());
            return tokenVm!.Token;
        }
        
        protected async Task SeedDatabase()
        {
            await _fixture.EnsureDatabaseSeededAsync();
        }
    }
}
