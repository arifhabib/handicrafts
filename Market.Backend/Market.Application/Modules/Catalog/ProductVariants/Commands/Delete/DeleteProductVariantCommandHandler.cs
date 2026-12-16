namespace Market.Application.Modules.Catalog.ProductVariants.Commands.Delete;

public sealed class DeleteProductVariantCommandHandler(IAppDbContext ctx)
    : IRequestHandler<DeleteProductVariantCommand, Unit>
{
    public async Task<Unit> Handle(DeleteProductVariantCommand request, CancellationToken ct)
    {
        var entity = await ctx.ProductVariants
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (entity is null)
            throw new MarketNotFoundException($"Varijanta (ID={request.Id}) nije pronađena.");

        // soft delete
        ctx.ProductVariants.Remove(entity);
        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
