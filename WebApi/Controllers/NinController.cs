
using Application.Common.Models;
using Application.Nins.Commands;
using Application.Nins.Queries;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;
public class NinController : ApiControllerBase
{
    [Route("sendotp")]
    [HttpPost]
    public async Task<ActionResult<ResponseDto>> SendOtp(SendOtpCommand command)
    {
        var response = await Mediator.Send(command);
        return Ok(response);
    }

    [Route("sync")]
    [HttpPost]
    public async Task<ActionResult<CustomerVm>> Sync(SyncDetailQuery query)
    {
        var response = await Mediator.Send(query);
        return Ok(response);
    }

    [HttpGet]
    public async Task<ActionResult<PaginatedList<CustomerVm>>> GetCustomers(int pageNumber, int pageSize, string search)
    {
        var response = await Mediator.Send(new GetCustomerQuery { PageNumber =pageNumber, PageSize=pageSize, Search = search });
        return Ok(response);
    }
}
