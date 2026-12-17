namespace Market.Application.Modules.Catalog.ProductVariants.Commands.Update;

public sealed class UpdateProductVariantCommandHandler(IAppDbContext ctx)
    : IRequestHandler<UpdateProductVariantCommand, Unit>
{
    public async Task<Unit> Handle(UpdateProductVariantCommand request, CancellationToken ct)
    {
        // 1) postoji li varijanta? (404)
        var entity = await ctx.ProductVariants
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        if (entity is null)
            throw new MarketNotFoundException($"Varijanta (ID={request.Id}) nije pronađena.");

        // 2) postoji li proizvod? (404)
        bool productExists = await ctx.Products
            .AnyAsync(x => x.Id == request.ProductId, ct);
        if (!productExists)
            throw new MarketNotFoundException($"Proizvod (ID={request.ProductId}) nije pronađen.");

        var size = Clean(request.Size);
        var color = Clean(request.Color);
        var dimension = Clean(request.Dimension);

        // 3) ista kombinacija – među OSTALIM varijantama (409)
        bool exists = await ctx.ProductVariants
            .AnyAsync(x => x.Id != request.Id
                        && x.ProductId == request.ProductId
                        && x.Size == size
                        && x.Color == color
                        && x.Dimension == dimension, ct);
        if (exists)
            throw new MarketConflictException("Varijanta sa ovom veličinom, bojom i dimenzijom već postoji za ovaj proizvod.");

        // 4) promijeni i snimi
        entity.ProductId = request.ProductId;
        entity.Size = size;
        entity.Color = color;
        entity.Dimension = dimension;
        entity.Price = request.Price;
        entity.StockQuantity = request.StockQuantity;
        entity.IsEnabled = request.IsEnabled;

        await ctx.SaveChangesAsync(ct);
        return Unit.Value;
    }

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}