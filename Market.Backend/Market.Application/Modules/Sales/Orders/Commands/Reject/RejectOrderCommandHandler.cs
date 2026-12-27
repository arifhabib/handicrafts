using Market.Application.Modules.Sales.Orders.Common;
using Market.Domain.Entities.Sales;

namespace Market.Application.Modules.Sales.Orders.Commands.Reject;

public sealed class RejectOrderCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<RejectOrderCommand>
{
    public async Task Handle(RejectOrderCommand request, CancellationToken ct)
    {
        var order = await ctx.Orders
            .FirstOrDefaultAsync(o => o.Id == request.Id, ct)
            ?? throw new MarketNotFoundException($"Narudžba (ID={request.Id}) nije pronađena.");

        // odbiti se može narudžba koja čeka ili je potvrđena, ali još nije plaćena;
        
        if (order.Status != OrderStatusType.Draft && order.Status != OrderStatusType.Confirmed)
        {
            throw new MarketBusinessRuleException("order.reject.notAllowed",
                $"Narudžba u statusu {order.Status} se ne može odbiti.");
        }

        string reason = request.Reason.Trim();
        var oldStatus = order.Status;

        // potvrđena narudžba je već skinula zalihe – vraćaju se
        if (OrderStock.IsReserved(oldStatus))
        {
            await OrderStock.ReleaseAsync(ctx, order.Id, ct);
        }

        order.Status = OrderStatusType.Cancelled;
        order.RejectionReason = reason;
        order.ReadyByDate = null; // obećani rok više ne važi

        ctx.OrderStatusHistory.Add(new OrderStatusHistoryEntity
        {
            OrderId = order.Id,
            FromStatus = oldStatus,
            ToStatus = OrderStatusType.Cancelled,
            ChangedAtUtc = DateTime.UtcNow,
            ChangedByUserId = currentUser.UserId,
            Note = reason
        });

        await ctx.SaveChangesAsync(ct);
    }
}