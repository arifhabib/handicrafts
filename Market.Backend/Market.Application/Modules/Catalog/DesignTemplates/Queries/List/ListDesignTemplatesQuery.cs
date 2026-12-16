

namespace Market.Application.Modules.Catalog.DesignTemplates.Queries.List;

public sealed class ListDesignTemplatesQuery: BasePagedQuery<ListDesignTemplatesQueryDto>
{
   
    public int? PersonalizationTypeId { get; init; }
    
    public string? Search { get; init; }

    public bool? OnlyEnabled { get; init; }

}
