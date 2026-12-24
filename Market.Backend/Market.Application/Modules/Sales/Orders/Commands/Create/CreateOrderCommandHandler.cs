using Market.Domain.Entities.Sales;
using System.Globalization;

namespace Market.Application.Modules.Sales.Orders.Commands.Create;

public class CreateOrderCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<CreateOrderCommand, int>
{
    public async Task<int> Handle(CreateOrderCommand request, CancellationToken ct)
    {
        // Input format (items not empty, quantities, duplicates) is checked by CreateOrderCommandValidator.
        var userId = currentUser.UserId
            ?? throw new MarketUnauthorizedException("Korisnik nije prijavljen.");

        #region Create order and set basic properties
        var nowUtc = DateTime.UtcNow;
        var order = new OrderEntity
        {
            ReferenceNumber = GenerateReferenceNumber(nowUtc),
            MarketUserId = userId,
            OrderedAtUtc = nowUtc,
            Status = OrderStatusType.Draft,
            TotalAmount = 0m, //
            Note = request.Note
        };
        ctx.Orders.Add(order);

        // prvi zapis u historiji: narudžba je kreirana i čeka potvrdu radnje
        ctx.OrderStatusHistory.Add(new OrderStatusHistoryEntity
        {
            Order = order,
            FromStatus = null,
            ToStatus = OrderStatusType.Draft,
            ChangedAtUtc = nowUtc,
            ChangedByUserId = userId
        });
        #endregion

        #region Load products from database and prepare a map

        // pokupiti sve id-ove proizvoda koji se naručuju
        List<int> productIds = request.Items.Select(ri => ri.ProductId).ToList(); // ne treba hashset jer filter se radi u bazi

        List<ProductEntity> products = await ctx.Products
            .Where(p => productIds.Contains(p.Id)) //<-- dorada nakon nastave za poboljsanje performansi: filtrirati samo proizvode koji su u request.Items
            .AsNoTracking()
            .ToListAsync(ct);

        Dictionary<int, ProductEntity> productsMap = products.ToDictionary(x => x.Id);
        #endregion

        #region Load Variants, personalization types and design templates

        List<int> variantsIds = request.Items
            .Where(i => i.ProductVariantId != null)
            .Select(i => i.ProductVariantId!.Value)
            .ToList();

        Dictionary<int, ProductVariantEntity> variantsMap = await ctx.ProductVariants
            .Where(v => variantsIds.Contains(v.Id))
            .AsNoTracking()
            .ToDictionaryAsync(v => v.Id, ct);

        HashSet<int> productsWithVariants = (await ctx.ProductVariants
            .Where(v => productIds.Contains(v.ProductId) && v.IsEnabled)
            .Select(v => v.ProductId)
            .Distinct()
            .ToListAsync(ct))
            .ToHashSet();

        List<int> typeIds = products
            .Where(p => p.PersonalizationTypeId != null)
            .Select(p => p.PersonalizationTypeId!.Value)
            .ToList();

        Dictionary<int, PersonalizationTypeEntity> typesMap = await ctx.PersonalizationTypes
            .Where(t => typeIds.Contains(t.Id))
            .AsNoTracking()
            .ToDictionaryAsync(t => t.Id, ct);

        List<int> templateIds = request.Items
            .Where(i => i.DesignTemplateId != null)
            .Select(i => i.DesignTemplateId!.Value)
            .ToList();

        Dictionary<int, DesignTemplateEntity> templatesMap = await ctx.DesignTemplates
            .Where(t => templateIds.Contains(t.Id))
            .AsNoTracking()
            .ToDictionaryAsync(t => t.Id, ct);

        Dictionary<(int ProductId, int? VariantId), decimal> requestedTotals = request.Items
            .GroupBy(i => (i.ProductId, i.ProductVariantId))
            .ToDictionary(g => (g.Key.ProductId, g.Key.ProductVariantId), g => g.Sum(i => i.Quantity));

        #endregion

        #region Create order items and calculate totals

        // za demo svrhe, svi proizvodi imaju 5% popusta
        decimal discountPercent = 0.05m;

        foreach (var item in request.Items)
        {
            ProductEntity? product = productsMap.GetValueOrDefault(item.ProductId); //<--- bolja performansa O(n) jer koristi dictionary

            if (product is null)
            {
                throw new MarketNotFoundException($"Proizvod (ID={item.ProductId}) nije pronađen.");
            }

            if (!product.IsEnabled)
            {
                throw new MarketBusinessRuleException("order.product.disabled",
                    $"Proizvod {product.Name} je onemogućen i ne može se naručiti.");
            }


            #region Variant and stock

            ProductVariantEntity? variant = null;

            if (item.ProductVariantId is not null)
            {
                variant = variantsMap.GetValueOrDefault(item.ProductVariantId.Value);

                if (variant is null || variant.ProductId != product.Id)
                {
                    throw new MarketNotFoundException($"Opcija (ID={item.ProductVariantId}) proizvoda {product.Name}nije pronađena");
                }
                if (!variant.IsEnabled)
                {
                    throw new MarketBusinessRuleException("order.variant.disabled",
                        $"Odabrana opcija proizvoda {product.Name} više nije dostupna");
                }
            }
            else if (productsWithVariants.Contains(product.Id))
            {
                throw new MarketBusinessRuleException("order.variant.required",
                    $"Za proizvod {product.Name} odaberite opciju (veličinu, boju ili dimenziju)");
            }
            int stock = variant?.StockQuantity ?? product.StockQuantity;
            decimal requested = requestedTotals[(item.ProductId, item.ProductVariantId)];

            if (requested > stock)
            {
                throw new MarketBusinessRuleException("order.product.insufficientStock",
                    $"Nema dovoljno zaliha za proizvod {product.Name} (dostupno: {stock}, traženo: {requested}).");
            }



            #endregion
            #region Personalization

            decimal? personalizationPrice = null;
            string? text = string.IsNullOrWhiteSpace(item.PersonalizationText) ? null : item.PersonalizationText.Trim();
            bool hasDesign = item.PersonalizationTypeId is not null || text is not null
                || item.PersonalizationImageUrl is not null || item.DesignTemplateId is not null;

            if (product.PersonalizationTypeId is null)
            {
                // obični proizvod ne smije imati dizajn
                if (hasDesign)
                {
                    throw new MarketBusinessRuleException("order.personalization.notAllowed",
                        $"Proizvod {product.Name} se ne personalizira.");
                }
            }
            else
            {
                // personalizovani proizvod se naručuje samo s dizajnom svoje vrste
                if (item.PersonalizationTypeId != product.PersonalizationTypeId)
                {
                    throw new MarketBusinessRuleException("order.personalization.required",
                        $"Proizvod {product.Name} se naručuje kroz dizajner (nedostaje dizajn).");
                }

                PersonalizationTypeEntity? type = typesMap.GetValueOrDefault(product.PersonalizationTypeId.Value);

                if (type is null || !type.IsEnabled)
                {
                    throw new MarketBusinessRuleException("order.personalization.disabled",
                        $"Personalizacija proizvoda {product.Name} trenutno nije dostupna.");
                }

                if (text is not null && !type.AllowsText)
                {
                    throw new MarketBusinessRuleException("order.personalization.textNotAllowed",
                        $"{type.Name} ne prima tekst.");
                }

                if (text is not null && type.MaxTextLength is not null && text.Length > type.MaxTextLength)
                {
                    throw new MarketBusinessRuleException("order.personalization.textTooLong",
                        $"Tekst za {type.Name} može imati najviše {type.MaxTextLength} znakova.");
                }

                if (item.PersonalizationImageUrl is not null && !type.AllowsImage)
                {
                    throw new MarketBusinessRuleException("order.personalization.imageNotAllowed",
                        $"{type.Name} ne prima vlastite slike.");
                }

                if (item.DesignTemplateId is not null)
                {
                    DesignTemplateEntity? template = templatesMap.GetValueOrDefault(item.DesignTemplateId.Value);

                    // motiv mora postojati i pripadati ovoj vrsti (motiv za majicu ne ide na bakrorez)
                    if (template is null || template.PersonalizationTypeId != type.Id)
                    {
                        throw new MarketNotFoundException($"Motiv (ID={item.DesignTemplateId}) za {type.Name} nije pronađen.");
                    }

                    if (!template.IsEnabled)
                    {
                        throw new MarketBusinessRuleException("order.personalization.templateDisabled",
                            $"Motiv {template.Name} više nije dostupan.");
                    }
                }

                // dizajn ne smije biti prazan
                if (text is null && item.PersonalizationImageUrl is null && item.DesignTemplateId is null)
                {
                    throw new MarketBusinessRuleException("order.personalization.empty",
                        $"Dizajn za {product.Name} je prazan: dodajte tekst, sliku ili motiv.");
                }

                personalizationPrice = type.PriceKm;
            }

            #endregion

            // cijena: varijanta (ako postoji) ili proizvod, plus personalizacija – sve iz baze, ne od klijenta
            decimal unitPrice = (variant?.Price ?? product.Price) + (personalizationPrice ?? 0m);

            decimal subtotal = RoundMoney(unitPrice * item.Quantity);
            decimal discountAmount = RoundMoney(subtotal * discountPercent);
            decimal total = RoundMoney(subtotal - discountAmount);

            var orderItem = new OrderItemEntity
            {
                Order = order,
                ProductId = item.ProductId,
                ProductVariantId = variant?.Id,
                Quantity = item.Quantity,
                UnitPrice = unitPrice,
                Subtotal = subtotal,
                DiscountPercent = discountPercent,
                DiscountAmount = discountAmount,
                Total = total,
                PersonalizationTypeId = product.PersonalizationTypeId,
                PersonalizationText = text,
                PersonalizationImageUrl = item.PersonalizationImageUrl,
                DesignTemplateId = item.DesignTemplateId,
                PersonalizationPrice = personalizationPrice
            };


            ctx.OrderItems.Add(orderItem);
            order.TotalAmount += RoundMoney(orderItem.Total);
        }
        #endregion

        await ctx.SaveChangesAsync(ct);

        return order.Id;
    }

    /// <summary>
    /// Human-readable reference number, e.g. <c>ORD-20261019-1A2B3C4D</c> (date + 8 random hex characters).
    /// </summary>
    private static string GenerateReferenceNumber(DateTime nowUtc)
    {
        var random = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        return string.Create(CultureInfo.InvariantCulture, $"ORD-{nowUtc:yyyyMMdd}-{random}");
    }

    private static decimal RoundMoney(decimal value)
    {
        return Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}
