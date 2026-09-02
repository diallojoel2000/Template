using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.Common.Models;
using Application.IntegrationTests.Setup;
using Application.Roles.Commands;
using Application.Roles.Queries;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace Application.IntegrationTests;

public class RolesControllerTests : Testing
{
    public RolesControllerTests(TestingFixture fixture) : base(fixture)
    {
    }

    [Fact]
    public async Task GetAppRoles_ReturnsRolesList()
    {
        await SeedDatabase();
        var token = await GetToken();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync("/Roles");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var roles = await response.Content.ReadFromJsonAsync<List<AppRoleVm>>();
        roles.Should().NotBeNull();
        roles.Should().Contain(r => r.Name == "Administrator");
    }

    [Fact]
    public async Task GetRoleMatrix_ReturnsRoleMatrix()
    {
        await SeedDatabase();
        var token = await GetToken();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync("/Roles/GetRoleMatrix");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var matrix = await response.Content.ReadFromJsonAsync<RoleMatrix>();
        matrix.Should().NotBeNull();
        matrix!.Roles.Should().NotBeEmpty();
        matrix.Permissions.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateRole_WithValidName_ReturnsSuccess()
    {
        await SeedDatabase();
        var token = await GetToken();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var command = new CreateRoleCommand
        {
            RoleName = "Test Role " + Guid.NewGuid().ToString("N")[..6]
        };

        var response = await _client.PostAsJsonAsync("/Roles", command);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<ResponseDto>();
        responseDto.Should().NotBeNull();
        responseDto!.DisplayMessage.Should().Be("Role was created successfully");
    }

    [Fact]
    public async Task CreateRole_WithEmptyName_ReturnsBadRequest()
    {
        await SeedDatabase();
        var token = await GetToken();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var command = new CreateRoleCommand
        {
            RoleName = ""
        };

        var response = await _client.PostAsJsonAsync("/Roles", command);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateRole_WithDuplicateName_ReturnsBadRequest()
    {
        await SeedDatabase();
        var token = await GetToken();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var command = new CreateRoleCommand
        {
            RoleName = "Administrator"
        };

        var response = await _client.PostAsJsonAsync("/Roles", command);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateRoleMatrix_ReturnsSuccess()
    {
        await SeedDatabase();
        var token = await GetToken();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var matrixResponse = await _client.GetAsync("/Roles/GetRoleMatrix");
        var matrix = await matrixResponse.Content.ReadFromJsonAsync<RoleMatrix>();
        var permissionId = matrix!.Permissions.First().Id!;

        var newRole = new Domain.Entities.AppRole { Name = "Matrix Test Role" };
        _context.AppRoles.Add(newRole);
        await _context.SaveChangesAsync(default);

        var encryptedRoleId = _encryptionService.UrlSafeEncryptAes(newRole.Id.ToString());

        var command = new UpdateRoleMatrixCommand
        {
            RoleId = encryptedRoleId,
            PermissionId = permissionId,
            HasPermission = true
        };

        var response = await _client.PostAsJsonAsync("/Roles/UpdateRoleMatrix", command);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var responseDto = await response.Content.ReadFromJsonAsync<ResponseDto>();
        responseDto.Should().NotBeNull();
        responseDto!.DisplayMessage.Should().Be("Role matrix was updated successfully");
    }

    [Fact]
    public async Task GetAppRoles_WithoutToken_ReturnsUnauthorized()
    {
        _client.DefaultRequestHeaders.Authorization = null;

        var response = await _client.GetAsync("/Roles");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
