using Application.Authentication.Commands;
using Application.Common.Interfaces;
using Application.Common.Models;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;

namespace Application.IntegrationTests.Setup
{
    [Collection("Database Collection")]
    public abstract class Testing : IAsyncLifetime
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

        public async Task InitializeAsync()
        {
            // Reset database before each test to ensure isolation
            await ResetState();
        }

        public Task DisposeAsync()
        {
            // Cleanup after each test if needed
            return Task.CompletedTask;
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
