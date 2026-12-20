using Market.Application.Modules.Catalog.ProductVariants.Commands.Create;
using Market.Shared.Constants;
using Market.Application.Modules.Catalog.ProductVariants.Commands.Delete;
using Market.Application.Modules.Catalog.ProductVariants.Queries.GetById;
using Market.Application.Modules.Catalog.ProductVariants.Commands.Update;
using Market.Application.Modules.Catalog.ProductVariants.Queries.List;
using Market.Application.Modules.Catalog.ProductVariants.Queries.Options;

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

        [HttpDelete("{id:int}")]
        [Authorize(Policy = PolicyNames.Admin)]
        public async Task Delete(int id, CancellationToken ct)
        {
            await sender.Send(new DeleteProductVariantCommand { Id = id }, ct);
        }
        [HttpGet("{id:int}")]
        [AllowAnonymous]
        public async Task<GetProductVariantByIdQueryDto> GetById(int id, CancellationToken ct)
        {
            return await sender.Send(new GetProductVariantByIdQuery { Id = id }, ct);
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = PolicyNames.Admin)]
        public async Task Update(int id, UpdateProductVariantCommand command, CancellationToken ct)
        {
            command.Id = id;
            await sender.Send(command, ct);
        }
        [HttpGet]
        [AllowAnonymous]
        public async Task<PageResult<ListProductVariantsQueryDto>> List([FromQuery] ListProductVariantsQuery query, CancellationToken ct)
        {
            return await sender.Send(query, ct);
        }

        /// <summary>Sizes and colors for the catalog filters, e.g. <c>GET /ProductVariants/options</c>.</summary>
        [HttpGet("options")]
        [AllowAnonymous]
        public async Task<GetProductVariantOptionsQueryDto> Options(CancellationToken ct)
        {
            return await sender.Send(new GetProductVariantOptionsQuery(), ct);
        }
    }
}
