namespace Market.Application.Modules.Catalog.PersonalizationTypes.Queries.GetById;

public sealed class GetPersonalizationTypeByIdQueryDto
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required decimal PriceKm { get; init; }
    public required int ProductionDays { get; init; }
    public required bool AllowsText { get; init; }
    public required bool AllowsImage { get; init; }
    public int? MaxTextLength { get; init; }
    public int? MinImageWidthPx { get; init; }
    public required bool IsEnabled { get; init; }
}
