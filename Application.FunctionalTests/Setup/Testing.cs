using Application.Authentication.Commands;
using Application.Common.Interfaces;
using Application.Common.Models;
using Domain.Entities;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Newtonsoft.Json;
using static Infrastructure.Persistence.InitialiserExtensions;

namespace Application.IntegrationTests.Setup
{
    [CollectionDefinition("Sequential Tests", DisableParallelization = true)]
    [Collection("Sequential Tests")]
    public partial class Testing : IAsyncLifetime
    {
        private static ITestDatabase _database = null!;
        private static CustomWebApplicationFactory _factory = null!;
        private static IServiceScopeFactory _scopeFactory = null!;
        public static HttpClient _client = null!;
        public static IEncryptionService _encryptionService = null!;
        public static IApplicationDbContext _context = null!;

        protected static void SetCurrentUser(IUser user)
        {
            _factory = new CustomWebApplicationFactory(_database.GetConnection(),user);

            _scopeFactory = _factory.Services.GetRequiredService<IServiceScopeFactory>();
            _client = _factory.CreateClient();
            _encryptionService = _scopeFactory.CreateScope().ServiceProvider.GetRequiredService<IEncryptionService>();
            _context = _scopeFactory.CreateScope().ServiceProvider.GetRequiredService<IApplicationDbContext>();
        }
        private IUser ClearUser()
        {
            var user = Mock.Of<IUser>(u => u.Id == "" && u.Username == "");
            return user;
        }
        public async Task InitializeAsync()
        {
            _database = await TestDatabaseFactory.CreateAsync();

            _factory = new CustomWebApplicationFactory(_database.GetConnection(), ClearUser());

            _scopeFactory = _factory.Services.GetRequiredService<IServiceScopeFactory>();
            _client = _factory.CreateClient();
            _encryptionService = _scopeFactory.CreateScope().ServiceProvider.GetRequiredService<IEncryptionService>();
            _context = _scopeFactory.CreateScope().ServiceProvider.GetRequiredService<IApplicationDbContext>();
            await ResetState();
        }
        public static async Task ResetState()
        {
            try
            {
                await _database.ResetAsync();
            }
            catch (Exception)
            {
            }

            
        }
       
        public static async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request)
        {
            using var scope = _scopeFactory.CreateScope();

            var mediator = scope.ServiceProvider.GetRequiredService<ISender>();

            return await mediator.Send(request);
        }

        public static async Task SendAsync(IBaseRequest request)
        {
            using var scope = _scopeFactory.CreateScope();

            var mediator = scope.ServiceProvider.GetRequiredService<ISender>();

            await mediator.Send(request);
        }
        
        public static async Task<string> GetToken()
        {
            await SeedDatabase();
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
        public static async Task SeedDatabase()
        {
            using var scope = _scopeFactory.CreateScope();
            var initialiser = scope.ServiceProvider.GetRequiredService<ApplicationDbContextInitialiser>();
            await initialiser.SeedAsync();
        }

        async Task IAsyncLifetime.DisposeAsync()
        {
            await _database.DisposeAsync();
            await _factory.DisposeAsync();
        }
    }
}
