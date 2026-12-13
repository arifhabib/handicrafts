namespace Market.Application.Modules.Catalog.PersonalizationTypes.Commands.Create;

public sealed class CreatePersonalizationTypeCommand : IRequest<int>, IPersonalizationTypeInput
{
    public required string Name { get; set; }
    public string? Description { get; set; }
    public required decimal PriceKm { get; set; }
    public required int ProductionDays { get; set; }
    public bool AllowsText { get; set; }
    public bool AllowsImage { get; set; }
    public int? MaxTextLength { get; set; }
    public int? MinImageWidthPx { get; set; }

    /// <summary>New types are enabled unless the client sends <c>false</c>.</summary>
    public bool IsEnabled { get; set; } = true;
}
