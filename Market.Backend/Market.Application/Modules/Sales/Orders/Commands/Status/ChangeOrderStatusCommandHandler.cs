using Market.Application.Modules.Sales.Orders.Common;
using Market.Domain.Entities.Sales;

namespace Market.Application.Modules.Sales.Orders.Commands.Status;

/// <summary>
/// Handler for changing order status
/// </summary>
public class ChangeOrderStatusCommandHandler(IAppDbContext db, IAppCurrentUser currentUser) : IRequestHandler<ChangeOrderStatusCommand>
{
    public async Task Handle(ChangeOrderStatusCommand request, CancellationToken ct)
    {
        // Defense in depth: the endpoint is already protected by the "Admin" policy.
        if (!currentUser.IsAdmin)
            throw new MarketForbiddenException("Samo administrator može mijenjati status narudžbe.");

        var order = await db.Orders
            .FirstOrDefaultAsync(o => o.Id == request.Id, ct)
            ?? throw new MarketNotFoundException($"Narudžba (ID={request.Id}) nije pronađena.");

        // Validate status transition
        ValidateStatusTransition(order.Status, request.NewStatus);

        var oldStatus = order.Status;

        // otkazana plaćena narudžba vraća zalihe (povrat novca dolazi u #15)
        if (request.NewStatus == OrderStatusType.Cancelled && OrderStock.IsReserved(oldStatus))
        {
            await OrderStock.ReleaseAsync(db, order.Id, ct);
        }

        // Update status
        order.Status = request.NewStatus;

        // svaka promjena statusa ide u historiju (ko, kad, iz kojeg u koji)
        db.OrderStatusHistory.Add(new OrderStatusHistoryEntity
        {
            OrderId = order.Id,
            FromStatus = oldStatus,
            ToStatus = request.NewStatus,
            ChangedAtUtc = DateTime.UtcNow,
            ChangedByUserId = currentUser.UserId
        });

        // If marking as paid, set paid date
        if (request.NewStatus == OrderStatusType.Paid && !order.PaidAtUtc.HasValue)
        {
            order.PaidAtUtc = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(ct);
    }

    private static void ValidateStatusTransition(OrderStatusType current, OrderStatusType next)
    {
        // Narudžba na čekanju se potvrđuje (PUT /Orders/{id}/confirm, s rokom izrade) ili odbija
        // (PUT /Orders/{id}/reject, s razlogom) – ne ovdje, jer ovdje nema roka ni razloga.
        if (current == OrderStatusType.Draft)
        {
            throw new MarketBusinessRuleException("order.status.useConfirmOrReject",
                "Narudžba na čekanju se potvrđuje s rokom izrade ili odbija uz razlog.");
        }

        if (current == OrderStatusType.Confirmed && next == OrderStatusType.Cancelled)
        {
            throw new MarketBusinessRuleException("order.status.useReject",
                "Potvrđena narudžba se odbija uz razlog.");
        }

        // Define valid transitions
        var validTransitions = new Dictionary<OrderStatusType, OrderStatusType[]>
        {
            { OrderStatusType.Draft, Array.Empty<OrderStatusType>() },
            { OrderStatusType.Confirmed, new[] { OrderStatusType.Paid } },
            { OrderStatusType.Paid, new[] { OrderStatusType.Completed, OrderStatusType.Cancelled } },
            { OrderStatusType.Completed, Array.Empty<OrderStatusType>() },
            { OrderStatusType.Cancelled, Array.Empty<OrderStatusType>() }
        };

        if (!validTransitions.ContainsKey(current))
        {
            throw new MarketBusinessRuleException("order.status.unknown", $"Nepoznat trenutni status: {current}.");
        }

        if (!validTransitions[current].Contains(next))
        {
            throw new MarketBusinessRuleException("order.status.invalidTransition",
                $"Status se ne može promijeniti iz {current} u {next}. " +
                $"Dozvoljeni prelazi: {string.Join(", ", validTransitions[current])}.");
        }
    }
}
