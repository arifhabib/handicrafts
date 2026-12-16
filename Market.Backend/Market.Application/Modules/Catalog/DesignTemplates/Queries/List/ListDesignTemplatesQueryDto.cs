

namespace Market.Application.Modules.Catalog.DesignTemplates.Queries.List;

public sealed class ListDesignTemplatesQueryDto
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required string ImageUrl { get; init; }
    public required int PersonalizationTypeId { get; init; }
    public required string PersonalizationTypeName { get; init; }
    public required bool IsEnabled { get; init; }

}
