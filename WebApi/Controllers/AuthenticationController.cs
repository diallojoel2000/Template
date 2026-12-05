using Application.Authentication.Commands;
using Application.Common.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

public class AuthenticationController : ApiControllerBase
{
    [AllowAnonymous]
    [HttpPost]
    [Route("Login")]
    public async Task<ActionResult<ResponseDto<TokenVm>>> Login(LoginCommand command)
    {
        var response = await Mediator.Send(command);
        return Respond(response, StatusCodes.Status401Unauthorized);
    }

    [AllowAnonymous]
    [HttpPost]
    [Route("Logout")]
    public async Task<IActionResult> Logout()
    {
        await Mediator.Send(new LogoutCommand { Token = await GetAccessTokenAsync() });
        return Ok();
    }

    [AllowAnonymous]
    [HttpPost]
    [Route("RefreshToken")]
    public async Task<ActionResult<ResponseDto>> RefreshToken()
    {
        var response = await Mediator.Send(new RefreshTokenCommand { Token = await GetAccessTokenAsync() });
        return Respond(response, StatusCodes.Status401Unauthorized);
    }

    private async Task<string?> GetAccessTokenAsync()
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            var authHeader = Request.Headers.Authorization.ToString();
            if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                token = authHeader.Substring("Bearer ".Length).Trim();
            }
        }
        return token;
    }
}
