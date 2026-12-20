namespace Market.Application.Modules.Catalog.ProductVariants.Queries.Options;

public sealed class GetProductVariantOptionsQueryHandler(IAppDbContext ctx)
    : IRequestHandler<GetProductVariantOptionsQuery, GetProductVariantOptionsQueryDto>
{
    /// <summary>Clothing sizes in their natural order; any other size goes after them, alphabetically.</summary>
    private static readonly string[] SizeOrder = ["XS", "S", "M", "L", "XL", "XXL", "XXXL"];

    public async Task<GetProductVariantOptionsQueryDto> Handle(GetProductVariantOptionsQuery request, CancellationToken ct)
    {
        // only variants that a customer can actually see: enabled variant of an enabled product in an enabled category
        var visible = ctx.ProductVariants
            .AsNoTracking()
            .Where(v => v.IsEnabled && v.Product!.IsEnabled && v.Product.Category!.IsEnabled);

        var sizes = await visible
            .Where(v => v.Size != null)
            .Select(v => v.Size!)
            .Distinct()
            .ToListAsync(ct);

        var colors = await visible
            .Where(v => v.Color != null)
            .Select(v => v.Color!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync(ct);

        return new GetProductVariantOptionsQueryDto
        {
            Sizes = sizes
                .OrderBy(s => Array.IndexOf(SizeOrder, s.ToUpperInvariant()) is var i && i >= 0 ? i : int.MaxValue)
                .ThenBy(s => s)
                .ToList(),
            Colors = colors
        };
    }
}
