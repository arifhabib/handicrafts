

namespace Market.Application.Modules.Sales.Orders.Commands.Cancel
{
    public sealed class CancelMyOrderCommandValidator: AbstractValidator<CancelMyOrderCommand>
    {
        public CancelMyOrderCommandValidator()
        {
            RuleFor(x => x.Id).GreaterThan(0);
        }
    }
}
