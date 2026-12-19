namespace Market.Application.Modules.Catalog.ProductVariants.Queries.GetById;

public sealed class GetProductVariantByIdQueryValidator : AbstractValidator<GetProductVariantByIdQuery>
{
    public GetProductVariantByIdQueryValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Id mora biti pozitivan");
    }
}
