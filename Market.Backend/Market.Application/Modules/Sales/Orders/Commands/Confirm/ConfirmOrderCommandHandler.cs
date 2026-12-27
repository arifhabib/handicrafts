using Market.Application.Modules.Sales.Orders.Common;
using Market.Domain.Entities.Sales;

namespace Market.Application.Modules.Sales.Orders.Commands.Confirm;

public sealed class ConfirmOrderCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<ConfirmOrderCommand>
{
    public async Task Handle(ConfirmOrderCommand request, CancellationToken ct)
    {
        var order = await ctx.Orders
            .FirstOrDefaultAsync(o => o.Id == request.Id, ct)
            ?? throw new MarketNotFoundException($"Narudžba (ID={request.Id}) nije pronađena.");

        // samo narudžba koja čeka
        if (order.Status != OrderStatusType.Draft)
        {
            throw new MarketBusinessRuleException("order.confirm.notDraft",
                $"Može se potvrditi samo narudžba na čekanju. Trenutni status: {order.Status}.");
        }

        // najduži rok izrade personalizacije 
        int productionDays = await ctx.OrderItems
            .Where(i => i.OrderId == order.Id && i.PersonalizationType != null)
            .Select(i => (int?)i.PersonalizationType!.ProductionDays)
            .MaxAsync(ct) ?? 0;

        DateTime earliest = DateTime.UtcNow.Date.AddDays(productionDays);

        if (request.ReadyByDate.Date < earliest)
        {
            throw new MarketBusinessRuleException("order.confirm.readyTooSoon",
                $"Rok ne može biti prije {earliest:dd.MM.yyyy.}: izrada personalizacije traje {productionDays} dana.");
        }

        // potvrdom se roba rezerviše za kupca: zalihe se skidaju (409 ako ih više nema dovoljno)
        await OrderStock.ReserveAsync(ctx, order.Id, ct);

        var oldStatus = order.Status;

        order.Status = OrderStatusType.Confirmed;
        order.ReadyByDate = request.ReadyByDate.Date;

        
        ctx.OrderStatusHistory.Add(new OrderStatusHistoryEntity
        {
            OrderId = order.Id,
            FromStatus = oldStatus,
            ToStatus = OrderStatusType.Confirmed,
            ChangedAtUtc = DateTime.UtcNow,
            ChangedByUserId = currentUser.UserId,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim()
        });

        // promjena narudžbe i zapis u historiju idu jednim SaveChanges (atomarno)
        await ctx.SaveChangesAsync(ct);
    }
}
