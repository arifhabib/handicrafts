namespace Market.Application.Modules.Catalog.ProductVariants.Queries.GetById;

public sealed class GetProductVariantByIdQueryHandler(IAppDbContext ctx)
    : IRequestHandler<GetProductVariantByIdQuery, GetProductVariantByIdQueryDto>
{
    public async Task<GetProductVariantByIdQueryDto> Handle(GetProductVariantByIdQuery request, CancellationToken ct)
    {
        var dto = await ctx.ProductVariants
            .AsNoTracking()
            .Where(x => x.Id == request.Id)
            .Select(x => new GetProductVariantByIdQueryDto
            {
                Id = x.Id,
                ProductId = x.ProductId,
                ProductName=x.Product!.Name,
                Size = x.Size,
                Color = x.Color,
                Dimension = x.Dimension,
                Price = x.Price,
                StockQuantity = x.StockQuantity,
                IsEnabled = x.IsEnabled

            })
            .FirstOrDefaultAsync(ct);
        return dto ?? throw new MarketNotFoundException($"Varijanta (ID={request.Id} nije pronađena.");

    }
}

