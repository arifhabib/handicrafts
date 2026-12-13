namespace Market.Application.Modules.Catalog.PersonalizationTypes.Commands.Update;

public sealed class UpdatePersonalizationTypeCommand : IRequest<Unit>, IPersonalizationTypeInput
{
    [JsonIgnore]
    public int Id { get; set; }

    public required string Name { get; set; }
    public string? Description { get; set; }
    public required decimal PriceKm { get; set; }
    public required int ProductionDays { get; set; }
    public bool AllowsText { get; set; }
    public bool AllowsImage { get; set; }
    public int? MaxTextLength { get; set; }
    public int? MinImageWidthPx { get; set; }
    public required bool IsEnabled { get; set; }
}
