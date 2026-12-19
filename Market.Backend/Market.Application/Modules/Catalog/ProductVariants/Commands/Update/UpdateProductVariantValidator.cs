
namespace Market.Application.Modules.Catalog.ProductVariants.Commands.Update;

public sealed class UpdateProductVariantCommandValidator : AbstractValidator<UpdateProductVariantCommand>
{
    public UpdateProductVariantCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);

        RuleFor(x => x.ProductId)
            .GreaterThan(0).WithMessage("Proizvod je obavezan.");

        RuleFor(x => x.Size).MaximumLength(ProductVariantEntity.Constraints.SizeMaxLength);
        RuleFor(x => x.Color).MaximumLength(ProductVariantEntity.Constraints.ColorMaxLength);
        RuleFor(x => x.Dimension).MaximumLength(ProductVariantEntity.Constraints.DimensionMaxLength);

        // varijanta mora imati BAR JEDNO od tri obilježja
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.Size)
                    || !string.IsNullOrWhiteSpace(x.Color)
                    || !string.IsNullOrWhiteSpace(x.Dimension))
            .OverridePropertyName("Size")
            .WithMessage("Unesite veličinu, boju ili dimenziju.");

        RuleFor(x => x.Price)
            .InclusiveBetween(ProductVariantEntity.Constraints.PriceMin, ProductVariantEntity.Constraints.PriceMax)
            .WithMessage("Cijena mora biti između 0,01 i 10000 KM.")
            .PrecisionScale(18, 2, true).WithMessage("Cijena može imati najviše 2 decimale.");

        RuleFor(x => x.StockQuantity)
            .GreaterThanOrEqualTo(0).WithMessage("Zaliha ne može biti negativna.");
    }
}
