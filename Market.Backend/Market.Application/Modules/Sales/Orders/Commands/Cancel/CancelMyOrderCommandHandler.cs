using Market.Application.Modules.Sales.Orders.Common;
using Market.Domain.Entities.Sales;

namespace Market.Application.Modules.Sales.Orders.Commands.Cancel;

public sealed class CancelMyOrderCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
: IRequestHandler<CancelMyOrderCommand>
{
    public async Task Handle(CancelMyOrderCommand request, CancellationToken ct)
    {
        var order = await ctx.Orders
            .FirstOrDefaultAsync(o => o.Id == request.Id && o.MarketUserId == currentUser.UserId, ct)
            ?? throw new MarketNotFoundException($"Narudzba (ID= {request.Id}) nije pronađena. ");

        if (order.Status != OrderStatusType.Draft && order.Status != OrderStatusType.Confirmed)
        {
            throw new MarketBusinessRuleException("order.cancel.notAllowed",
                $"Narudzba u statusu {order.Status} se vise ne moze otkazati. Javite se radnji.");
        }
        var oldStatus = order.Status;
        if (OrderStock.IsReserved(oldStatus))
        {
            await OrderStock.ReleaseAsync(ctx, order.Id, ct);
        }
        order.Status = OrderStatusType.Cancelled;
        order.ReadyByDate = null;

        ctx.OrderStatusHistory.Add(new OrderStatusHistoryEntity
        {
            OrderId = order.Id,
            FromStatus = oldStatus,
            ToStatus = OrderStatusType.Cancelled,
            ChangedAtUtc = DateTime.UtcNow,
            ChangedByUserId = currentUser.UserId,
            Note = "Otkazao kupac."



        });
        await ctx.SaveChangesAsync(ct);
    }


}
