using Market.Domain.Entities.Sales;
namespace Market.Application.Modules.Sales.Orders.Commands.Confirm
{
    public sealed class ConfirmOrderCommandValidator:AbstractValidator<ConfirmOrderCommand>
    {
        public ConfirmOrderCommandValidator()
        {
            RuleFor(x => x.Id).GreaterThan(0);
            RuleFor(x => x.ReadyByDate)
                .Must(date => date.Date >= DateTime.UtcNow.Date)
                .WithMessage("Rok izrade ne moze biti u proslosti");

            RuleFor(x=>x.Note)
                .MaximumLength(OrderStatusHistoryEntity.Constraints.NoteMaxLength)
                            .WithMessage($"Napomena može imati najviše {OrderStatusHistoryEntity.Constraints.NoteMaxLength} znakova.");

        }
    }
}
