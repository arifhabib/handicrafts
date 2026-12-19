namespace Market.Application.Modules.Catalog.ProductVariants.Queries.GetById;

public sealed class GetProductVariantByIdQueryDto
{
    public required int Id { get; init; }
    public required int ProductId { get; init; }
    public required string ProductName { get; init; }
    public string? Size { get; init; }
    public string? Color { get; init; }
    public string? Dimension { get; init; }
    public required decimal Price { get; init; }
    public required int StockQuantity { get; init; }
    public required bool IsEnabled { get; init; }
}
