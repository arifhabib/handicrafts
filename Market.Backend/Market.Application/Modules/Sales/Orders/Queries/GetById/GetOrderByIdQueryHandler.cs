namespace Market.Application.Modules.Sales.Orders.Queries.GetById;

public sealed class GetOrderByIdQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
        : IRequestHandler<GetOrderByIdQuery, GetOrderByIdQueryDto>
{

    public async Task<GetOrderByIdQueryDto> Handle(GetOrderByIdQuery request, CancellationToken ct)
    {
        var q = ctx.Orders
            .Where(c => c.Id == request.Id);

        if (!currentUser.IsAdmin)
        {
            q = q.Where(x => x.MarketUserId == currentUser.UserId);
        }

        var dto = await q
            .Select(x => new GetOrderByIdQueryDto
            {
                Id = x.Id,
                ReferenceNumber = x.ReferenceNumber,
                User = new GetByIdOrderQueryDtoUser
                {
                    UserFirstname = x.MarketUser!.Firstname,
                    UserLastname = x.MarketUser!.Lastname,
                    UserAddress = x.MarketUser!.Address,
                    UserCity = x.MarketUser!.City,
                },
                OrderedAtUtc = x.OrderedAtUtc,
                PaidAtUtc = x.PaidAtUtc,
                Status = x.Status,
                TotalAmount = x.TotalAmount,
                Note = x.Note,
                ReadyByDate = x.ReadyByDate,
                RejectionReason = x.RejectionReason,
                MaxProductionDays = x.Items
                    .Where(i => i.PersonalizationType != null)
                    .Max(i => (int?)i.PersonalizationType!.ProductionDays) ?? 0,
                StatusHistory = x.StatusHistory
                    .OrderBy(h => h.ChangedAtUtc)
                    .Select(h => new GetByIdOrderQueryDtoStatusChange
                    {
                        FromStatus = h.FromStatus,
                        ToStatus = h.ToStatus,
                        ChangedAtUtc = h.ChangedAtUtc,
                        ChangedByName = h.ChangedByUser != null ? h.ChangedByUser.Firstname + " " + h.ChangedByUser.Lastname : null,
                        Note = h.Note
                    })
                    .ToList(),
                //"x.Items" ili "ctx.OrderItems.Where(x => x.OrderId == x.Id)"
                Items = x.Items.Select(i => new GetByIdOrderQueryDtoItem
                {
                    Id = i.Id,
                    Product = new GetByIdOrderQueryDtoItemProduct
                    {
                        ProductId = i.ProductId,
                        ProductName = i.Product!.Name,
                        ProductCategoryName = i.Product!.Category!.Name
                    },
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    Subtotal = i.Subtotal,
                    DiscountAmount = i.DiscountAmount,
                    DiscountPercent = i.DiscountPercent,
                    Total = i.Total,
                    VariantLabel = i.ProductVariant == null
                        ? null
                        : (i.ProductVariant.Size ?? "")
                          + (i.ProductVariant.Size != null && i.ProductVariant.Color != null ? " / " : "")
                          + (i.ProductVariant.Color ?? "")
                          + ((i.ProductVariant.Size != null || i.ProductVariant.Color != null) && i.ProductVariant.Dimension != null ? " / " : "")
                          + (i.ProductVariant.Dimension ?? ""),
                    Personalization = i.PersonalizationTypeId == null
                        ? null
                        : new GetByIdOrderQueryDtoItemPersonalization
                        {
                            PersonalizationTypeId = i.PersonalizationTypeId.Value,
                            TypeName = i.PersonalizationType!.Name,
                            Text = i.PersonalizationText,
                            ImageUrl = i.PersonalizationImageUrl,
                            DesignTemplateName = i.DesignTemplate != null ? i.DesignTemplate.Name : null,
                            DesignTemplateImageUrl = i.DesignTemplate != null ? i.DesignTemplate.ImageUrl : null,
                            Price = i.PersonalizationPrice
                        }
                }).ToList()
            }).FirstOrDefaultAsync(ct);

        if (dto == null)
        {
            throw new MarketNotFoundException($"Narudžba (ID={request.Id}) nije pronađena.");
        }

        return dto;
    }
}
