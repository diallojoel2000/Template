using Application.IntegrationTests.Setup;
using FluentAssertions;
using Application.Common.Models;
using Application.Users;
using Newtonsoft.Json;
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;

namespace Application.IntegrationTests;

public class UserTests : Testing
{
    public UserTests(TestingFixture fixture) : base(fixture)
    {
    }

    [Theory]
    [MemberData(nameof(ValidPagesQueries))]
    public async Task CanGetUsers(GetPagedUsersQuery query)
    {
        await SeedDatabase();

        var token = await GetToken();

        var search = string.IsNullOrEmpty(query.Search) ? "" : $"&search={query.Search}";
        var request = new ApiRequest
        {
            Url = $"{_client.BaseAddress}Users?pageNumber={query.PageNumber}&pageSize={query.PageSize}{search}",
            AccessToken = token,
            Method = HttpMethod.Get
        };

        var response = await new HttpServices(_client).SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var jsonString = await response.Content.ReadAsStringAsync();
        var users = JsonConvert.DeserializeObject<PaginatedList<UsersVm>>(jsonString);
        users.Should().NotBeNull();
        users!.Items.Count.Should().BeGreaterThan(0);
    }
    [Fact]
    public async Task CanReturnEmpty()
    {
        await SeedDatabase();

        var token = await GetToken();

        var query = new GetPagedUsersQuery
        {
            PageNumber = 1,
            PageSize = 2,
            Search = "DoesNotExist"
        };

        var request = new ApiRequest
        {
            Url = $"{_client.BaseAddress}Users?pageNumber={query.PageNumber}&pageSize={query.PageSize}&search={query.Search}",
            AccessToken = token,
            Method = HttpMethod.Get
        };

        var response = await new HttpServices(_client).SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var jsonString = await response.Content.ReadAsStringAsync();
        var users = JsonConvert.DeserializeObject<PaginatedList<UsersVm>>(jsonString);
        users.Should().NotBeNull();
        users!.Items.Count.Should().Be(0);
    }

    public static IEnumerable<object[]> ValidPagesQueries => new List<object[]>
    {
        new object[]
        {
            new GetPagedUsersQuery
            {
                PageNumber = 1,
                PageSize = 2,
                Search ="admin@localhost"
             },
        },
        new object[]
        {
            new GetPagedUsersQuery
            {
                PageNumber = 1,
                PageSize = 2,
             },
        },
    };

    [Fact]
    public async Task CreateUser_WithValidDetails_ReturnsSuccess()
    {
        await SeedDatabase();
        var token = await GetToken();
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var adminRole = await _context.AppRoles.FirstAsync(r => r.Name == "Administrator");
        var encryptedRoleId = _encryptionService.UrlSafeEncryptAes(adminRole.Id.ToString());

        var command = new CreateUserCommand
        {
            FullName = "New Test User",
            UserName = "newuser_" + Guid.NewGuid().ToString("N")[..6],
            Email = "newuser_" + Guid.NewGuid().ToString("N")[..6] + "@localhost.com",
            Password = "Password123!",
            AppRoleId = encryptedRoleId
        };

        var response = await _client.PostAsJsonAsync("/Users", command);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<ResponseDto>();
        responseDto.Should().NotBeNull();
        responseDto!.IsSuccess.Should().BeTrue();
        responseDto.DisplayMessage.Should().Be("User was created successfully");
    }

    [Fact]
    public async Task CreateUser_WithInvalidEmail_ReturnsBadRequest()
    {
        await SeedDatabase();
        var token = await GetToken();
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var command = new CreateUserCommand
        {
            FullName = "New User",
            UserName = "newuser",
            Email = "invalid-email-format",
            Password = "Password123!",
            AppRoleId = ""
        };

        var response = await _client.PostAsJsonAsync("/Users", command);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AdminResetPassword_WithValidUser_ReturnsSuccess()
    {
        await SeedDatabase();
        var token = await GetToken();
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var userResponse = await _client.GetAsync("/Users?pageNumber=1&pageSize=10");
        var jsonString = await userResponse.Content.ReadAsStringAsync();
        var users = JsonConvert.DeserializeObject<PaginatedList<UsersVm>>(jsonString);
        var targetUser = users!.Items.First();

        var command = new Application.Users.Commands.ResetPassword.AdminPasswordResetCommand
        {
            UserId = targetUser.Id
        };

        var response = await _client.PostAsJsonAsync("/Users/AdminResetPassword", command);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<ResponseDto>();
        responseDto.Should().NotBeNull();
    }

    [Fact]
    public async Task AdminResetPassword_WithInvalidUser_ReturnsUserDoesNotExist()
    {
        await SeedDatabase();
        var token = await GetToken();
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var command = new Application.Users.Commands.ResetPassword.AdminPasswordResetCommand
        {
            UserId = "non-existent-user-id"
        };

        var response = await _client.PostAsJsonAsync("/Users/AdminResetPassword", command);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var responseDto = await response.Content.ReadFromJsonAsync<ResponseDto>();
        responseDto.Should().NotBeNull();
        responseDto!.IsSuccess.Should().BeFalse();
        responseDto.DisplayMessage.Should().Be("User does not exist");
    }
}
