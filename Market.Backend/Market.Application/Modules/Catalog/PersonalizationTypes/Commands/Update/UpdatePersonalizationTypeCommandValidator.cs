namespace Market.Application.Modules.Catalog.PersonalizationTypes.Commands.Update;

public sealed class UpdatePersonalizationTypeCommandValidator : AbstractValidator<UpdatePersonalizationTypeCommand>
{
    public UpdatePersonalizationTypeCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        PersonalizationTypeRules.Apply(this);
    }
}
