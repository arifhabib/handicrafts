namespace Market.Application.Modules.Catalog.Products.Queries.List;

public sealed class ListProductsQuery : BasePagedQuery<ListProductsQueryDto>
{
    /// <summary>Search by product name (contains, case-insensitive). (optional)</summary>
    public string? Search { get; init; }

    /// <summary>Only products of this category. (optional)</summary>
    public int? CategoryId { get; init; }

    /// <summary>Only products that have an enabled variant in this size. (optional)</summary>
    public string? Size { get; init; }

    /// <summary>Only products that have an enabled variant in this color. (optional)</summary>
    public string? Color { get; init; }

    /// <summary>Only products that can be ordered now. (optional)</summary>
    public bool? InStockOnly { get; init; }
}
