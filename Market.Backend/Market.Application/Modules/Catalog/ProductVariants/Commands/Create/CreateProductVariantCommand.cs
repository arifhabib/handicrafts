namespace Market.Application.Modules.Catalog.ProductVariants.Commands.Create
{
    public sealed class CreateProductVariantCommand : IRequest<int>
    {
        public required int ProductId { get; set; }
        public  string? Size { get; set; }
        public  string? Color { get; set; }
        public string? Dimension { get; set; }
        public required decimal Price { get; set; }
        public required int StockQuantity { get; set; }
        public bool IsEnabled { get; set; }=true;
    }
}