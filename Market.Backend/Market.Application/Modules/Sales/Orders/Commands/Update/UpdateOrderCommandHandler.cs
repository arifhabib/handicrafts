using Market.Domain.Entities.Sales;

namespace Market.Application.Modules.Sales.Orders.Commands.Update;

public class UpdateOrderCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<UpdateOrderCommand, int>
{
    public async Task<int> Handle(UpdateOrderCommand request, CancellationToken ct)
    {
        // Input format (items not empty, quantities, duplicates) is checked by UpdateOrderCommandValidator.

        #region Querying existing order and set basic properties
        var q = ctx.Orders
            .Where(x => x.Id == request.Id);

        if (!currentUser.IsAdmin)
        {
            q = q.Where(x => x.MarketUserId == currentUser.UserId);
        }

        var order = await q
            .FirstOrDefaultAsync(ct);

        if (order is null)
            throw new MarketNotFoundException($"Narudžba (ID={request.Id}) nije pronađena.");

        if (order.Status != OrderStatusType.Draft)
            throw new MarketBusinessRuleException("order.update.notDraft",
                $"Narudžba {order.ReferenceNumber} se ne može mijenjati jer nije u statusu Draft.");

        order.Note = request.Note;
        order.TotalAmount = 0m;
        #endregion

        #region Query existing order items

        List<OrderItemEntity> exisingOrderItems = await ctx.OrderItems
                   .Where(oi => oi.OrderId == order.Id)
                   //.AsNoTracking() // ne smije biti AsNoTracking jer želimo update orderItema
                   .ToListAsync(ct); //<--- prihvatljivo za peformanse: jedan (1) sql upit za sve iteme

        Dictionary<int, OrderItemEntity> exisingOrderItemsMap = exisingOrderItems.ToDictionary(x => x.Id); //mapa postojecih itema po ID-u

        #endregion

        #region Delete order items that are not in the API request

        var itemsToDelete = exisingOrderItems
            .Where(oi => request.Items.All(ri => ri.Id != oi.Id))
            .ToList();

        ctx.OrderItems.RemoveRange(itemsToDelete);

        #endregion

        #region Load products, variants of existing items and products with options

        // pokupiti sve id-ove proizvoda koji se naručuju
        List<int> productIds = request.Items.Select(ri => ri.ProductId).ToList(); // ne treba hashset jer filter se radi u bazi

        List<ProductEntity> products = await ctx.Products
            .Where(p => productIds.Contains(p.Id))
            .AsNoTracking()
            .ToListAsync(ct);

        Dictionary<int, ProductEntity> productsMap = products.ToDictionary(x => x.Id);

        // varijante koje postojeće stavke već imaju (izmjena ih ne mijenja)
        List<int> variantIds = exisingOrderItems
            .Where(oi => oi.ProductVariantId != null)
            .Select(oi => oi.ProductVariantId!.Value)
            .ToList();

        Dictionary<int, ProductVariantEntity> variantsMap = await ctx.ProductVariants
            .Where(v => variantIds.Contains(v.Id))
            .AsNoTracking()
            .ToDictionaryAsync(v => v.Id, ct);

        // proizvodi s aktivnim varijantama – novu stavku za njih admin ne dodaje ovdje (nema izbor opcije)
        HashSet<int> productsWithVariants = (await ctx.ProductVariants
            .Where(v => productIds.Contains(v.ProductId) && v.IsEnabled)
            .Select(v => v.ProductId)
            .Distinct()
            .ToListAsync(ct))
            .ToHashSet();
        #endregion

        #region Resolve every requested item (product, existing item, variant)

        var lines = new List<(UpdateOrderCommandItem Item, ProductEntity Product, OrderItemEntity? Existing, ProductVariantEntity? Variant)>();
        var plainProductIds = new HashSet<int>();

        foreach (var item in request.Items)
        {
            ProductEntity? product = productsMap.GetValueOrDefault(item.ProductId); //<--- O(1) jer koristi dictionary

            if (product is null)
            {
                throw new MarketNotFoundException($"Proizvod (ID={item.ProductId}) nije pronađen.");
            }

            if (!product.IsEnabled)
            {
                throw new MarketBusinessRuleException("order.product.disabled",
                    $"Proizvod {product.Name} je onemogućen i ne može se naručiti.");
            }

            OrderItemEntity? existing = null;
            if (item.Id != 0)
            {
                existing = exisingOrderItemsMap.GetValueOrDefault(item.Id); //<--- O(1) jer koristi dictionary
                if (existing is null)
                {
                    throw new MarketNotFoundException($"Stavka narudžbe (ID={item.Id}) nije pronađena u narudžbi (ID={order.Id}).");
                }
            }

            // Stavka s opcijom (varijantom) ili dizajnom ih zadržava: admin joj mijenja samo količinu.
            // Drugi proizvod bi značio drugu opciju i drugi dizajn – to kupac bira u prodavnici.
            bool hasOptions = existing is not null
                && (existing.ProductVariantId is not null || existing.PersonalizationTypeId is not null);

            ProductVariantEntity? variant = null;

            if (hasOptions)
            {
                if (existing!.ProductId != item.ProductId)
                {
                    throw new MarketBusinessRuleException("order.item.productLocked",
                        $"Stavci (ID={item.Id}) s opcijom ili dizajnom ne može se promijeniti proizvod. Obrišite je i dodajte novu kroz prodavnicu.");
                }

                if (existing.ProductVariantId is not null)
                {
                    variant = variantsMap.GetValueOrDefault(existing.ProductVariantId.Value);
                    if (variant is null)
                    {
                        throw new MarketBusinessRuleException("order.variant.removed",
                            $"Opcija stavke {product.Name} više ne postoji, pa se stavka ne može mijenjati.");
                    }
                }
            }
            else
            {
                // obična stavka: proizvod s opcijama ili personalizacijom se ovdje ne može izabrati
                if (productsWithVariants.Contains(product.Id) || product.PersonalizationTypeId is not null)
                {
                    throw new MarketBusinessRuleException("order.item.needsOptions",
                        $"Proizvod {product.Name} ima opcije ili personalizaciju, pa ga kupac naručuje kroz prodavnicu.");
                }

                // isti obični proizvod samo jednom (kao pri kreiranju)
                if (!plainProductIds.Add(product.Id))
                {
                    throw new MarketBusinessRuleException("order.item.duplicate",
                        $"Proizvod {product.Name} se ne može pojaviti više puta u narudžbi.");
                }
            }

            lines.Add((item, product, existing, variant));
        }
        #endregion

        #region Check stock, update or create order items and calculate totals

        // Stock is only checked, not reserved or decremented.
        // Ukupno traženo po proizvodu i varijanti: dvije personalizovane šolje troše iste zalihe.
        Dictionary<(int ProductId, int? VariantId), decimal> requestedTotals = lines
            .GroupBy(l => (l.Product.Id, l.Variant?.Id))
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Item.Quantity));

        // za demo svrhe, svi proizvodi imaju 5% popusta
        decimal discountPercent = 0.05m;

        foreach (var (item, product, existing, variant) in lines)
        {
            int stock = variant?.StockQuantity ?? product.StockQuantity;
            decimal requested = requestedTotals[(product.Id, variant?.Id)];

            if (requested > stock)
            {
                throw new MarketBusinessRuleException("order.product.insufficientStock",
                    $"Nema dovoljno zaliha za proizvod {product.Name} (dostupno: {stock}, traženo: {requested}).");
            }

            // trenutna cijena proizvoda ili varijante + cijena personalizacije iz trenutka narudžbe
            decimal unitPrice = (variant?.Price ?? product.Price) + (existing?.PersonalizationPrice ?? 0m);

            decimal subtotal = RoundMoney(unitPrice * item.Quantity);
            decimal discountAmount = RoundMoney(subtotal * discountPercent);
            decimal total = RoundMoney(subtotal - discountAmount);

            OrderItemEntity orderItem;

            if (existing is null)
            {
                // insert logic
                orderItem = new OrderItemEntity
                {
                    Order = order,
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = unitPrice,
                    Subtotal = subtotal,
                    DiscountPercent = discountPercent,
                    DiscountAmount = discountAmount,
                    Total = total
                };

                ctx.OrderItems.Add(orderItem);
            }
            else
            {
                // update logic: obična stavka smije dobiti drugi proizvod (provjeren gore, cijena je
                // njegova trenutna); stavka s opcijom ili dizajnom zadržava svoj proizvod (provjereno gore).
                orderItem = existing;
                orderItem.ProductId = item.ProductId;
                orderItem.Quantity = item.Quantity;
                orderItem.UnitPrice = unitPrice;
                orderItem.Subtotal = subtotal;
                orderItem.DiscountPercent = discountPercent;
                orderItem.DiscountAmount = discountAmount;
                orderItem.Total = total;
            }

            order.TotalAmount += RoundMoney(orderItem.Total);
        }
        #endregion

        await ctx.SaveChangesAsync(ct);

        return order.Id;
    }
    private static decimal RoundMoney(decimal value)
    {
        return Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}