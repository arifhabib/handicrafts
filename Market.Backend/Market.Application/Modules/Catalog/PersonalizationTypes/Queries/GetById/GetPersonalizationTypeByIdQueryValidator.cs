namespace Market.Application.Modules.Catalog.PersonalizationTypes.Queries.GetById;

public sealed class GetPersonalizationTypeByIdQueryValidator : AbstractValidator<GetPersonalizationTypeByIdQuery>
{
    public GetPersonalizationTypeByIdQueryValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Id mora biti pozitivan broj.");
    }
}
