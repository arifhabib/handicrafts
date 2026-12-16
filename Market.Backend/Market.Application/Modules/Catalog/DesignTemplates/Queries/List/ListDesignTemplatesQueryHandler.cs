

namespace Market.Application.Modules.Catalog.DesignTemplates.Queries.List;

public sealed class ListDesignTemplatesQueryHandler(IAppDbContext ctx)
    :IRequestHandler<ListDesignTemplatesQuery,PageResult<ListDesignTemplatesQueryDto>>
{
    public async Task<PageResult<ListDesignTemplatesQueryDto>> Handle(
        ListDesignTemplatesQuery request, CancellationToken ct)
    {
        var q = ctx.DesignTemplates.AsNoTracking();

        if(request.PersonalizationTypeId is not null)
            q=q.Where(x=>x.PersonalizationTypeId == request.PersonalizationTypeId);

        if(!string.IsNullOrWhiteSpace(request.Search))
            q=q.Where(x=>x.Name.Contains(request.Search.Trim()));

        if (request.OnlyEnabled is not null)
            q = q.Where(x => x.IsEnabled == request.OnlyEnabled);

        var projected = q
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Select(x => new ListDesignTemplatesQueryDto
            {
                Id = x.Id,
                Name = x.Name,
                ImageUrl = x.ImageUrl,
                PersonalizationTypeId = x.PersonalizationTypeId,
                PersonalizationTypeName = x.PersonalizationType!.Name,
                IsEnabled = x.IsEnabled

            });
        return await PageResult<ListDesignTemplatesQueryDto>.FromQueryableAsync(projected, request.Paging, ct);

    }

}
