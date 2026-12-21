namespace Market.Application.Modules.Catalog.Products.Commands.Update;

public sealed class UpdateProductCommand : IRequest<Unit>
{
    [JsonIgnore]
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public required int StockQuantity { get; set; }
    public int CategoryId { get; set; }

    /// <summary>Personalization type (e.g. copper engraving) if customers personalize this product; null otherwise.</summary>
    public int? PersonalizationTypeId { get; set; }
    public required bool IsEnabled { get; set; }
}
