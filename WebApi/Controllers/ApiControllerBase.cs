using Application.Common.Messaging;
using Application.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[Authorize]
[ApiController]
[Route("[controller]")]

public class ApiControllerBase : ControllerBase
{
    private ISender _mediator = null!;

    protected ISender Mediator => _mediator ??= HttpContext.RequestServices.GetRequiredService<ISender>();

    protected ActionResult<ResponseDto> Respond(ResponseDto response, int failureStatusCode = StatusCodes.Status400BadRequest) =>
        response.IsSuccess ? Ok(response) : StatusCode(failureStatusCode, response);

    protected ActionResult<ResponseDto<T>> Respond<T>(ResponseDto<T> response, int failureStatusCode = StatusCodes.Status400BadRequest) =>
        response.IsSuccess ? Ok(response) : StatusCode(failureStatusCode, response);
}