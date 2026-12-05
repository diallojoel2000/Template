
using Application.Common.Models;
using Application.Roles;
using Application.Roles.Commands;
using Application.Roles.Queries;
using Application.Roles.Queries.GetRoles;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

public class RolesController : ApiControllerBase
{
    [HttpGet]
    [Route("GetRoleMatrix")]
    public async Task<ActionResult<RoleMatrix>> GetRoleMatrix()
    {
        var response = await Mediator.Send(new GetRoleMatrixQuery());
        return Ok(response);
    }
    [HttpGet]
    public async Task<ActionResult<List<AppRoleVm>>> GetAppRoles()
    {
        var response = await Mediator.Send(new GetAppRolesQuery());
        return Ok(response);
    }

    [HttpPost]
    public async Task<ActionResult<ResponseDto>> CreateRole(CreateRoleCommand command)
    {
        var response = await Mediator.Send(command);
        return Respond(response);
    }
    //
    [HttpPost]
    [Route("UpdateRoleMatrix")]
    public async Task<ActionResult<ResponseDto>> UpdateRoleMatrix(UpdateRoleMatrixCommand command)
    {
        var response = await Mediator.Send(command);
        return Respond(response);
    }
}
