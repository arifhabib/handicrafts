using Market.Domain.Entities.Sales;

namespace Market.Application.Modules.Sales.Orders.Common;

/// <summary>
/// Zalihe narudžbe: pri kreiranju se samo provjeravaju, a skidaju se kad radnja potvrdi narudžbu
/// (roba je tada stvarno rezervisana za kupca). Vraćaju se kad se potvrđena ili plaćena narudžba
/// otkaže ili odbije. Proizvod s varijantama ima zalihe po varijanti.
/// Metode samo mijenjaju entitete u ctx – snima ih handler koji ih poziva, istim SaveChanges
/// kao i promjenu statusa (atomarno).
/// </summary>
public static class OrderStock
{
    /// <summary>Statusi u kojima su zalihe narudžbe skinute.</summary>
    public static bool IsReserved(OrderStatusType status)
    {
        return status is OrderStatusType.Confirmed or OrderStatusType.Paid;
    }

    /// <summary>Skida zalihe za sve stavke narudžbe; 409 ako za neku stavku više nema dovoljno.</summary>
    public static async Task ReserveAsync(IAppDbContext ctx, int orderId, CancellationToken ct)
    {
        var (lines, products, variants) = await LoadAsync(ctx, orderId, ct);

        foreach (var line in lines)
        {
            if (line.VariantId is int variantId)
            {
                var variant = variants.GetValueOrDefault(variantId)
                    ?? throw new MarketBusinessRuleException("order.stock.variantRemoved",
                        "Opcija jedne stavke više ne postoji, pa se narudžba ne može potvrditi.");

                if (variant.StockQuantity < line.Quantity)
                    throw InsufficientStock(products.GetValueOrDefault(line.ProductId)?.Name, variant.StockQuantity, line.Quantity);

                variant.StockQuantity -= line.Quantity;
            }
            else
            {
                var product = products.GetValueOrDefault(line.ProductId)
                    ?? throw new MarketBusinessRuleException("order.stock.productRemoved",
                        "Proizvod jedne stavke više ne postoji, pa se narudžba ne može potvrditi.");

                if (product.StockQuantity < line.Quantity)
                    throw InsufficientStock(product.Name, product.StockQuantity, line.Quantity);

                product.StockQuantity -= line.Quantity;
            }
        }
    }

    /// <summary>Vraća zalihe za sve stavke narudžbe (otkazana ili odbijena potvrđena narudžba).</summary>
    public static async Task ReleaseAsync(IAppDbContext ctx, int orderId, CancellationToken ct)
    {
        var (lines, products, variants) = await LoadAsync(ctx, orderId, ct);

        foreach (var line in lines)
        {
            // obrisana varijanta ili proizvod: nema gdje vratiti, preskače se
            if (line.VariantId is int variantId)
            {
                if (variants.GetValueOrDefault(variantId) is { } variant)
                    variant.StockQuantity += line.Quantity;
            }
            else if (products.GetValueOrDefault(line.ProductId) is { } product)
            {
                product.StockQuantity += line.Quantity;
            }
        }
    }

    private sealed record Line(int ProductId, int? VariantId, int Quantity);

    /// <summary>Stavke zbrojene po proizvodu i varijanti + proizvodi i varijante koje EF prati (za izmjenu).</summary>
    private static async Task<(List<Line>, Dictionary<int, ProductEntity>, Dictionary<int, ProductVariantEntity>)> LoadAsync(
        IAppDbContext ctx, int orderId, CancellationToken ct)
    {
        var items = await ctx.OrderItems
            .Where(i => i.OrderId == orderId)
            .Select(i => new { i.ProductId, i.ProductVariantId, i.Quantity })
            .ToListAsync(ct);

        var lines = items
            .GroupBy(i => (i.ProductId, i.ProductVariantId))
            .Select(g => new Line(g.Key.ProductId, g.Key.ProductVariantId, (int)g.Sum(i => i.Quantity)))
            .ToList();

        var productIds = lines.Select(l => l.ProductId).Distinct().ToList();
        var variantIds = lines.Where(l => l.VariantId != null).Select(l => l.VariantId!.Value).Distinct().ToList();

        // bez AsNoTracking: zalihe se mijenjaju i snimaju
        var products = await ctx.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var variants = await ctx.ProductVariants
            .Where(v => variantIds.Contains(v.Id))
            .ToDictionaryAsync(v => v.Id, ct);

        return (lines, products, variants);
    }

    private static MarketBusinessRuleException InsufficientStock(string? productName, int available, int requested)
    {
        return new MarketBusinessRuleException("order.stock.insufficient",
            $"Nema dovoljno zaliha za proizvod {productName} (dostupno: {available}, potrebno: {requested}).");
    }
}
