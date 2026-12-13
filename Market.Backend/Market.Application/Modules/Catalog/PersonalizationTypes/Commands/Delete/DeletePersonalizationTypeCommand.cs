namespace Market.Application.Modules.Catalog.PersonalizationTypes.Commands.Delete;

public sealed class DeletePersonalizationTypeCommand : IRequest<Unit>
{
    public required int Id { get; set; }
}
