using Market.Application.Modules.Catalog.DesignTemplates.Commands.Create;
using Market.Shared.Constants;
using Market.Application.Modules.Catalog.DesignTemplates.Commands.Delete;
using Market.Application.Modules.Catalog.DesignTemplates.Queries.GetById;
using Market.Application.Modules.Catalog.DesignTemplates.Commands.Update;
using Market.Application.Modules.Catalog.DesignTemplates.Queries.List;
namespace Market.API.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class DesignTemplatesController(ISender sender) : ControllerBase
    {
        [HttpPost]
        [Authorize(Policy =PolicyNames.Admin)]
        public async Task<ActionResult<int>> Create(CreateDesignTemplateCommand command, CancellationToken ct)
        {
            int id = await sender.Send(command, ct);
            return Created($"/DesignTemplates/{id}", new { id });
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy =PolicyNames.Admin)]
        public async Task Delete (int id, CancellationToken ct)
        {
            await sender.Send(new DeleteDesignTemplateCommand { Id = id }, ct);
        }

        [HttpGet("{id:int}")]
        [AllowAnonymous]
        public async Task<GetDesignTemplateByIdQueryDto>GetById(int id,CancellationToken ct)
        {
            return await sender.Send(new GetDesignTemplateByIdQuery { Id = id }, ct);
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy =PolicyNames.Admin)]
        public async Task Update (int id, UpdateDesignTemplateCommand command, CancellationToken ct)
        {
            command.Id=id;
            await sender.Send(command, ct);

        }
        [HttpGet]
        [AllowAnonymous]
        public async Task<PageResult<ListDesignTemplatesQueryDto>> List([FromQuery] ListDesignTemplatesQuery query, CancellationToken ct)
        {
            return await sender.Send(query, ct);
        }
    }
}
