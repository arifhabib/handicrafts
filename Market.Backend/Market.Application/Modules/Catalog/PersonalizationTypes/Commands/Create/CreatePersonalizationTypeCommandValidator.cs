namespace Market.Application.Modules.Catalog.PersonalizationTypes.Commands.Create;

public sealed class CreatePersonalizationTypeCommandValidator : AbstractValidator<CreatePersonalizationTypeCommand>
{
    public CreatePersonalizationTypeCommandValidator()
    {
        PersonalizationTypeRules.Apply(this);
    }
}
