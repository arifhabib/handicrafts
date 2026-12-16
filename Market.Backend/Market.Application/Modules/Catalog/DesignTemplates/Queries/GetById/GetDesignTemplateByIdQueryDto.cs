

namespace Market.Application.Modules.Catalog.DesignTemplates.Queries.GetById;

public sealed class GetDesignTemplateByIdQueryDto
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required string ImageUrl {  get; init; }
    public required int PersonalizationTypeId { get; init; }
    public required string PersonalizationTypeName { get; init; }
    public required bool IsEnabled { get; init; }
}
