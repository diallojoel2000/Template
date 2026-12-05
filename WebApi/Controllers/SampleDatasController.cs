using Application.Common.Models;
using Application.SampleEntities.Commands;
using Application.SampleEntities.Queries;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers
{
    public class SampleDatasController : ApiControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<ResponseDto>> CreateSampleEntity(CreateSampleEntityCommand request)
        {
            var response = await Mediator.Send(request);
            return Ok(response);
        }

        [HttpPut]
        public async Task<ActionResult<ResponseDto>> UpdateSampleEntity(UpdateSampleEntityCommand request)
        {
            var response = await Mediator.Send(request);
            return Ok(response);
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult<ResponseDto>> DeleteSampleEntity(string id)
        {
            var response = await Mediator.Send(new DeleteSampleEntityCommand { Id = id });
            return Ok(response);
        }

        [HttpGet]
        public async Task<ActionResult<List<SampleEntityDto>>> GetSampleEntities()
        {
            var response = await Mediator.Send(new GetSampleEntitiesQuery());
            return Ok(response);
        }

        [HttpGet("paged")]
        public async Task<ActionResult<PaginatedList<SampleEntityDto>>> GetSampleEntitiesPaged([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
        {
            var response = await Mediator.Send(new GetSampleEntitiesPagedQuery { PageNumber = pageNumber, PageSize = pageSize });
            return Ok(response);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<SampleEntityDto>> GetSampleEntityById(string id)
        {
            var response = await Mediator.Send(new GetSampleEntityByIdQuery { Id = id });
            return Ok(response);
        }
    }
}
