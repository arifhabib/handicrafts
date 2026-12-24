using System;
using System.Collections.Generic;
using System.Text;
using Market.Domain.Entities.Sales;

namespace Market.Application.Modules.Sales.Orders.Commands.Reject
{
    public sealed class RejectOrderCommandValidator:AbstractValidator<RejectOrderCommand>
    {
        public RejectOrderCommandValidator()
        {
            RuleFor(x => x.Id).GreaterThan(0);

            RuleFor(x=>x.Reason)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Razlog odbijanja je obavezan.")
                .Must(r=>r.Trim().Length>=10).WithMessage("Razlog mora imati bar 10 znakova")
                .MaximumLength(OrderEntity.Constraints.RejectionReasonMaxLength)
                .WithMessage($"Razlog možze imati najvise {OrderEntity.Constraints.RejectionReasonMaxLength} znakova");
        }

    }
}
