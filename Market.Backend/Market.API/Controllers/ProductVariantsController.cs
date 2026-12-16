using Market.Application.Modules.Catalog.ProductVariants.Commands.Create;
using Market.Shared.Constants;

namespace Market.API.Controllers
{
    [ApiController]
    [Route("[controller]")]

    public class ProductVariantsController(ISender sender):ControllerBase
    {
        [HttpPost]
        [Authorize(Policy = PolicyNames.Admin)]
        public async Task<ActionResult<int>> Create(CreateProductVariantCommand command, CancellationToken ct)
        {
            int id = await sender.Send(command, ct);
            return Created($"/ProductVariants/{id}", new { id });
        }
    }
}
