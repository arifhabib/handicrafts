using Market.Domain.Common;

namespace Market.Domain.Entities.Catalog;

//varijanta proizvoda
public class ProductVariantEntity : BaseEntity
{
    public int ProductId { get; set; }
    public ProductEntity? Product { get; set; }


    public string? Size { get; set; }
    public string? Color { get; set; }
    public string? Dimension { get; set; }

    public decimal Price { get; set; }
    public int StockQuantity { get; set; }

    public bool IsEnabled { get; set; }

    public static class Constraints
    {
        public const int SizeMaxLength = 20;
        public const int ColorMaxLength = 30;
        public const int DimensionMaxLength = 30;
        public const decimal PriceMin = 0.01m;
        public const decimal PriceMax = 10000m;
    }


}
