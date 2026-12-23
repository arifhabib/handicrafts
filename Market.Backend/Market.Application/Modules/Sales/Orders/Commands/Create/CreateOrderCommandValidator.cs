using Market.Domain.Entities.Sales;

namespace Market.Application.Modules.Sales.Orders.Commands.Create;

public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Narudžba mora imati bar jednu stavku.");

        RuleFor(x => x.Items)
            .Must(items => items
            .Where(i => i.PersonalizationTypeId == null)
            .GroupBy(i => new { i.ProductId, i.ProductVariantId })
            .All(g => g.Count() == 1))
            .WithMessage("Isti proizvod (i opcija) se ne može pojaviti više puta u narudzbi")
            .When(x => x.Items is not null);


            
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId)
                .GreaterThan(0).WithMessage("Proizvod je obavezan.");

            item.RuleFor(i => i.Quantity)
                .GreaterThan(0).WithMessage("Količina mora biti veća od 0.")
                .Must(q => q == decimal.Truncate(q)).WithMessage("Količina mora biti cijeli broj.");

            item.RuleFor(i => i.ProductVariantId)
            .GreaterThan(0).WithMessage("Neispravna opcija proizvoda")
            .When(i => i.ProductVariantId is not null);

            item.RuleFor(i => i.PersonalizationTypeId)
            .GreaterThan(0).WithMessage("Neispravna vrsta personalizacije")
            .When(i => i.PersonalizationTypeId is not null);

            item.RuleFor(i => i.DesignTemplateId)
            .GreaterThan(0).WithMessage("Neispravan motiv. ")
            .When(i=>i.DesignTemplateId is not null);
            

            item.RuleFor(i => i.PersonalizationText)
    .MaximumLength(OrderItemEntity.Constraints.PersonalizationTextMaxLength)
    .WithMessage($"Tekst može imati najviše {OrderItemEntity.Constraints.PersonalizationTextMaxLength} znakova.");

            // samo slika koju je kupac poslao kroz naš upload, ne bilo koji link
            item.RuleFor(i => i.PersonalizationImageUrl)
                .MaximumLength(OrderItemEntity.Constraints.PersonalizationImageUrlMaxLength)
                .Must(url => url!.StartsWith("/uploads/personalizations/"))
                .WithMessage("Neispravna slika.")
                .When(i => i.PersonalizationImageUrl is not null);
        });
    }
}
