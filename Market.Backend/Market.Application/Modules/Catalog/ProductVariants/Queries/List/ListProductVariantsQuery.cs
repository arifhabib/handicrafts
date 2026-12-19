namespace Market.Application.Modules.Catalog.ProductVariants.Queries.List;

public sealed class ListProductVariantsQuery : BasePagedQuery<ListProductVariantsQueryDto>
{
    public int? ProductId { get; init; }

    public bool? OnlyEnabled { get; init; }
}