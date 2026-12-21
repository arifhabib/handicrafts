namespace Market.Application.Modules.Catalog.Products.Queries.List;

public sealed class ListProductsQueryDto
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required string? Description { get; set; }
    public required decimal Price { get; set; }
    public required int StockQuantity { get; set; }
    public required string CategoryName { get; set; } //<-- treba poboljsati
    public required bool IsEnabled { get; init; }

    /// <summary>True when the product has enabled variants (size, color, dimension) to choose from.</summary>
    public required bool HasVariants { get; init; }

    /// <summary>True when customers personalize the product (it is ordered through the designer).</summary>
    public required bool IsPersonalizable { get; init; }

    /// <summary>Relative image URL (e.g. <c>/uploads/products/{guid}.webp</c>) or null.</summary>
    public required string? ImageUrl { get; init; }
}
