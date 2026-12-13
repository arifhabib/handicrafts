namespace Market.Application.Modules.Catalog.PersonalizationTypes.Queries.GetById;

public sealed class GetPersonalizationTypeByIdQueryHandler(IAppDbContext ctx)
    : IRequestHandler<GetPersonalizationTypeByIdQuery, GetPersonalizationTypeByIdQueryDto>
{
    public async Task<GetPersonalizationTypeByIdQueryDto> Handle(GetPersonalizationTypeByIdQuery request, CancellationToken ct)
    {
        var dto = await ctx.PersonalizationTypes
            .AsNoTracking()
            .Where(x => x.Id == request.Id)
            .Select(x => new GetPersonalizationTypeByIdQueryDto
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                PriceKm = x.PriceKm,
                ProductionDays = x.ProductionDays,
                AllowsText = x.AllowsText,
                AllowsImage = x.AllowsImage,
                MaxTextLength = x.MaxTextLength,
                MinImageWidthPx = x.MinImageWidthPx,
                IsEnabled = x.IsEnabled
            })
            .FirstOrDefaultAsync(ct);

        return dto ?? throw new MarketNotFoundException($"Vrsta personalizacije (ID={request.Id}) nije pronađena.");
    }
}
