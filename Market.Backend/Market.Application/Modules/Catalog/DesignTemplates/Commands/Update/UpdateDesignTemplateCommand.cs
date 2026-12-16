
namespace Market.Application.Modules.Catalog.DesignTemplates.Commands.Update;

public sealed class UpdateDesignTemplateCommand : IRequest<Unit>
{
    [JsonIgnore]
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string ImageUrl { get; set; }
    public required int PersonalizationTypeId { get; set; }
    public required bool IsEnabled { get; set; }
         


}
