
namespace Market.Application.Modules.Catalog.ProductVariants.Queries.GetById;

public sealed class GetProductVariantByIdQuery : IRequest<GetProductVariantByIdQueryDto>
{
    public int Id { get; set; }
}

