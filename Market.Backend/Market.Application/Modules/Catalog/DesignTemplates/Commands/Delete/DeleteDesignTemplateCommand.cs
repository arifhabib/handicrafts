namespace Market.Application.Modules.Catalog.DesignTemplates.Commands.Delete;

public sealed class DeleteDesignTemplateCommand : IRequest<Unit>
{
    public required int Id { get; set; }
}