namespace Market.Application.Modules.Catalog.DesignTemplates.Queries.GetById;

public sealed class GetDesignTemplateByIdQueryHandler (IAppDbContext ctx)
    : IRequestHandler<GetDesignTemplateByIdQuery, GetDesignTemplateByIdQueryDto>
{
    public async Task<GetDesignTemplateByIdQueryDto> Handle(GetDesignTemplateByIdQuery request, CancellationToken ct)
    {
        var dto = await ctx.DesignTemplates
            .AsNoTracking()
            .Where(x=>x.Id == request.Id)
            .Select(x=>new GetDesignTemplateByIdQueryDto
            {
                Id = x.Id,
                Name = x.Name,
                ImageUrl = x.ImageUrl,
                PersonalizationTypeId=x.PersonalizationTypeId,
                PersonalizationTypeName=x.PersonalizationType!.Name,
                IsEnabled=x.IsEnabled

            })
            .FirstOrDefaultAsync(ct);
        return dto ?? throw new MarketNotFoundException($"Varijanta (ID={request.Id} nije pronađen.");

    }
}
