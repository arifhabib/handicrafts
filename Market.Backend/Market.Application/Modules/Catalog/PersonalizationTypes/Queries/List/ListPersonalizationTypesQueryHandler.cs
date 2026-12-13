namespace Market.Application.Modules.Catalog.PersonalizationTypes.Queries.List;

public sealed class ListPersonalizationTypesQueryHandler(IAppDbContext ctx)
    : IRequestHandler<ListPersonalizationTypesQuery, PageResult<ListPersonalizationTypesQueryDto>>
{
    public async Task<PageResult<ListPersonalizationTypesQueryDto>> Handle(
        ListPersonalizationTypesQuery request, CancellationToken ct)
    {
        var q = ctx.PersonalizationTypes.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
            q = q.Where(x => x.Name.Contains(request.Search.Trim()));

        if (request.OnlyEnabled is not null)
            q = q.Where(x => x.IsEnabled == request.OnlyEnabled);

        // Sorting is done in the database (before paging), so every page is sorted the same way.
        bool desc = string.Equals(request.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        var sorted = request.SortBy?.ToLowerInvariant() switch
        {
            "pricekm" => desc ? q.OrderByDescending(x => x.PriceKm) : q.OrderBy(x => x.PriceKm),
            "productiondays" => desc ? q.OrderByDescending(x => x.ProductionDays) : q.OrderBy(x => x.ProductionDays),
            _ => desc ? q.OrderByDescending(x => x.Name) : q.OrderBy(x => x.Name)
        };

        // ThenBy(Id) makes the order stable when values repeat, so paging never skips or repeats rows.
        var projected = sorted
            .ThenBy(x => x.Id)
            .Select(x => new ListPersonalizationTypesQueryDto
            {
                Id = x.Id,
                Name = x.Name,
                PriceKm = x.PriceKm,
                ProductionDays = x.ProductionDays,
                AllowsText = x.AllowsText,
                AllowsImage = x.AllowsImage,
                IsEnabled = x.IsEnabled
            });

        return await PageResult<ListPersonalizationTypesQueryDto>.FromQueryableAsync(projected, request.Paging, ct);
    }
}
