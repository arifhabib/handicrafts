

namespace Market.Application.Modules.Catalog.ProductVariants.Queries.List;

public sealed class ListProductVariantsQueryHandler(IAppDbContext ctx)
    : IRequestHandler<ListProductVariantsQuery, PageResult<ListProductVariantsQueryDto>>
{
    public async Task<PageResult<ListProductVariantsQueryDto>> Handle(
        ListProductVariantsQuery request, CancellationToken ct)
    {
        var q = ctx.ProductVariants.AsNoTracking();

        if (request.ProductId is not null)
            q = q.Where(x => x.ProductId == request.ProductId);

        if (request.OnlyEnabled is not null)
            q = q.Where(x => x.IsEnabled == request.OnlyEnabled);

        var projected = q
            .OrderBy(x => x.Price)
            .ThenBy(x => x.Id)
            .Select(x => new ListProductVariantsQueryDto
            {
                Id = x.Id,
                ProductId = x.ProductId,
                ProductName=x.Product!.Name,
                Size=x.Size,
                Color = x.Color,
                Dimension = x.Dimension,
                Price = x.Price,
                StockQuantity = x.StockQuantity,
                IsEnabled = x.IsEnabled

            });
        return await PageResult<ListProductVariantsQueryDto>.FromQueryableAsync(projected, request.Paging, ct);

    }

}
