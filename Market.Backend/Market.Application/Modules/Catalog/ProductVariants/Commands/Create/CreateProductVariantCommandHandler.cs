namespace Market.Application.Modules.Catalog.ProductVariants.Commands.Create;

public sealed class CreateProductVariantCommandHandler(IAppDbContext ctx)
    : IRequestHandler<CreateProductVariantCommand, int>
{
    public async Task<int> Handle(CreateProductVariantCommand request, CancellationToken ct)
    {
        // 1) postoji li proizvod? (404)
        bool productExists = await ctx.Products
            .AnyAsync(x => x.Id == request.ProductId, ct);
        if (!productExists)
            throw new MarketNotFoundException($"Proizvod (ID={request.ProductId}) nije pronađen.");

        // 2) prazan tekst → null, da "" i null budu isto
        var size = Clean(request.Size);
        var color = Clean(request.Color);
        var dimension = Clean(request.Dimension);

        // 3) ista kombinacija za isti proizvod ne smije postojati dvaput (409)
        bool exists = await ctx.ProductVariants
            .AnyAsync(x => x.ProductId == request.ProductId
                        && x.Size == size
                        && x.Color == color
                        && x.Dimension == dimension, ct);
        if (exists)
            throw new MarketConflictException("Varijanta sa ovom veličinom, bojom i dimenzijom već postoji za ovaj proizvod.");

        // 4) snimi
        var entity = new ProductVariantEntity
        {
            ProductId = request.ProductId,
            Size = size,
            Color = color,
            Dimension = dimension,
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            IsEnabled = request.IsEnabled
        };

        ctx.ProductVariants.Add(entity);
        await ctx.SaveChangesAsync(ct);

        return entity.Id;
    }

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}