namespace Market.Application.Modules.Catalog.PersonalizationTypes.Queries.List;

public sealed class ListPersonalizationTypesQueryDto
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required decimal PriceKm { get; init; }
    public required int ProductionDays { get; init; }
    public required bool AllowsText { get; init; }
    public required bool AllowsImage { get; init; }
    public required bool IsEnabled { get; init; }
}
