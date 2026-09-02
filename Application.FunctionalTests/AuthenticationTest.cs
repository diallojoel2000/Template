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
    public async Task RefreshToken_WithValidToken_ReturnsSuccess()
    {
        await SeedDatabase();
        var token = await GetToken();
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var command = new RefreshTokenCommand
        {
            Token = token
        };

        var response = await _client.PostAsJsonAsync("/Authentication/RefreshToken", command);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
