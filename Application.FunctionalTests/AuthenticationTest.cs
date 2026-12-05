using Application.Authentication.Commands;
using Application.Common.Models;
using Application.IntegrationTests.Setup;
using FluentAssertions;
using Newtonsoft.Json;
using System.Net;
using System.Net.Http.Json;
using System.Text;


namespace Application.IntegrationTests;

public class AuthenticationTest : Testing
{
    public AuthenticationTest(TestingFixture fixture) : base(fixture)
    {
    }

    [Fact]
    public async Task ShouldAuthenticateSucessfully()
    {
        await SeedDatabase();
        var request = new ApiRequest
        {
            Data = new LoginCommand
            {
                Username = _encryptionService.EncryptAes("admin@localhost"),
                Password = _encryptionService.EncryptAes("Administrator1!")
            },
            Url = $"{_client.BaseAddress}Authentication/Login",
            Method = HttpMethod.Post
        };

        var response = await new HttpServices(_client).SendAsync(request);

        var json = await response.Content.ReadAsStringAsync();
        var apiResponse = JsonConvert.DeserializeObject<ResponseDto<TokenVm>>(json);
        apiResponse.Should().NotBeNull();
        apiResponse!.IsSuccess.Should().BeTrue();
        //TokenVm tokenVm = JsonConvert.DeserializeObject<TokenVm>(apiResponse.Result.ToString());
        apiResponse.Result.Should().NotBeNull();
        apiResponse.Result.Token.Should().NotBeNull();
    }

    [Fact]
    public async Task ShouldReturnBadRequest()
    {
        await SeedDatabase();
        var data = new LoginCommand
        {
            Username = "administrator@loca",
            Password = "123A"
        };

        var message = new HttpRequestMessage();
        message.Headers.Add("Accept", "application/json");
        message.RequestUri = new Uri($"{_client.BaseAddress}Authentication/Login");
        message.Content = new StringContent(JsonConvert.SerializeObject(data), Encoding.UTF8, "application/json");
        message.Method = HttpMethod.Post;

        var response = await _client.SendAsync(message);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

    }

    [Fact]
    public async Task Logout_ReturnsOk()
    {
        await SeedDatabase();
        var request = new ApiRequest
        {
            Url = $"{_client.BaseAddress}Authentication/Logout",
            Method = HttpMethod.Post
        };

        var response = await new HttpServices(_client).SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task RefreshToken_WithEmptyToken_ReturnsBadRequest()
    {
        await SeedDatabase();
        var command = new RefreshTokenCommand
        {
            Token = ""
        };

        var response = await _client.PostAsJsonAsync("/Authentication/RefreshToken", command);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RefreshToken_WithValidTokenAndCookie_ReturnsNewToken()
    {
        await SeedDatabase();
        var (token, cookie) = await LoginAsync();

        var response = await SendRefreshAsync(token, cookie);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await response.Content.ReadFromJsonAsync<ResponseDto<TokenVm>>();
        dto!.IsSuccess.Should().BeTrue();
        dto.Result!.Token.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task RefreshToken_WithoutRefreshCookie_ReturnsUnauthorized()
    {
        await SeedDatabase();
        var (token, _) = await LoginAsync();

        var response = await SendRefreshAsync(token, null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RefreshToken_ReusingRotatedCookie_ReturnsUnauthorized()
    {
        await SeedDatabase();
        var (token, cookie) = await LoginAsync();

        (await SendRefreshAsync(token, cookie)).StatusCode.Should().Be(HttpStatusCode.OK);
        var replay = await SendRefreshAsync(token, cookie);

        replay.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsUnauthorizedAndLocksAfterFiveAttempts()
    {
        await SeedDatabase();
        var wrong = new LoginCommand
        {
            Username = _encryptionService.EncryptAes("admin@localhost"),
            Password = _encryptionService.EncryptAes("Wrong-Password1!")
        };

        for (var i = 0; i < 5; i++)
        {
            (await _client.PostAsJsonAsync("/Authentication/Login", wrong)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        var correct = new LoginCommand
        {
            Username = _encryptionService.EncryptAes("admin@localhost"),
            Password = _encryptionService.EncryptAes("Administrator1!")
        };
        (await _client.PostAsJsonAsync("/Authentication/Login", correct)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WithMalformedCipherText_ReturnsUnauthorized()
    {
        await SeedDatabase();
        var command = new LoginCommand { Username = "not-base64!!", Password = "also-not-base64!!" };

        var response = await _client.PostAsJsonAsync("/Authentication/Login", command);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<(string Token, string Cookie)> LoginAsync()
    {
        var login = new LoginCommand
        {
            Username = _encryptionService.EncryptAes("admin@localhost"),
            Password = _encryptionService.EncryptAes("Administrator1!")
        };
        var response = await _client.PostAsJsonAsync("/Authentication/Login", login);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dto = await response.Content.ReadFromJsonAsync<ResponseDto<TokenVm>>();
        var cookie = response.Headers.GetValues("Set-Cookie").First(c => c.StartsWith("refreshToken=")).Split(';')[0];
        return (dto!.Result!.Token, cookie);
    }

    private async Task<HttpResponseMessage> SendRefreshAsync(string token, string? cookie)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/Authentication/RefreshToken");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        if (cookie != null)
        {
            request.Headers.Add("Cookie", cookie);
        }
        return await _client.SendAsync(request);
    }
}
