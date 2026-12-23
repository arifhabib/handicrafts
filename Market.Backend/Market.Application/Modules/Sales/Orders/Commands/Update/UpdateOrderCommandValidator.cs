namespace Market.Application.Modules.Sales.Orders.Commands.Update;

public sealed class UpdateOrderCommandValidator : AbstractValidator<UpdateOrderCommand>
{
    public UpdateOrderCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Narudžba mora imati bar jednu stavku.");

        // "Isti proizvod samo jednom" provjerava handler: stavke s opcijom ili dizajnom (dvije personalizovane
        // šolje) smiju imati isti proizvod, a to se vidi tek iz postojećih stavki u bazi.

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            // Id = 0 means a new item; Id > 0 updates an existing item of this order.
            item.RuleFor(i => i.Id)
                .GreaterThanOrEqualTo(0).WithMessage("Id stavke ne može biti negativan.");

            item.RuleFor(i => i.ProductId)
                .GreaterThan(0).WithMessage("Proizvod je obavezan.");

            item.RuleFor(i => i.Quantity)
                .GreaterThan(0).WithMessage("Količina mora biti veća od 0.")
                .Must(q => q == decimal.Truncate(q)).WithMessage("Količina mora biti cijeli broj.");
        });
    }
}
