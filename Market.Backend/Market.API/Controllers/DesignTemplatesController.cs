using Market.Application.Modules.Catalog.DesignTemplates.Commands.Create;
using Market.Shared.Constants;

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

    }
}
