namespace Market.Application.Modules.Catalog.ProductVariants.Queries.Options;

public sealed class GetProductVariantOptionsQueryDto
{
    public required List<string> Sizes { get; init; }
    public required List<string> Colors { get; init; }
}
