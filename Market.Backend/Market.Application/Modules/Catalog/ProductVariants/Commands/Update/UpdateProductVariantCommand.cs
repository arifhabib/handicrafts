namespace Market.Application.Modules.Catalog.ProductVariants.Commands.Update
{
    public sealed class UpdateProductVariantCommand : IRequest<Unit>
    {
        [JsonIgnore]
        public int Id { get; set; }

        public required int ProductId { get; set; }
        public string? Size { get; set; }
        public string? Color { get; set; }
        public string? Dimension { get; set; }
        public required decimal Price { get; set; }
        public required int StockQuantity { get; set; }
        public required bool IsEnabled { get; set; }
    }
}