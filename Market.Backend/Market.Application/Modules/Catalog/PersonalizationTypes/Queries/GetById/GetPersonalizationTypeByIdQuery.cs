namespace Market.Application.Modules.Catalog.PersonalizationTypes.Queries.GetById;

public sealed class GetPersonalizationTypeByIdQuery : IRequest<GetPersonalizationTypeByIdQueryDto>
{
    public int Id { get; set; }
}
