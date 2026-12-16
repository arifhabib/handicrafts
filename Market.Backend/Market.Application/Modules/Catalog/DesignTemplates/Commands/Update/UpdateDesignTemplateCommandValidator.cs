namespace Market.Application.Modules.Catalog.DesignTemplates.Commands.Update;


public sealed class UpdateDesignTemplateCommandValidator : AbstractValidator<UpdateDesignTemplateCommand>
{

    public UpdateDesignTemplateCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Naziv je obavezan")
            .MaximumLength(DesignTemplateEntity.Constraints.NameMaxLength);
        RuleFor(x => x.ImageUrl)
            .NotEmpty().WithMessage("Slika je obavezna")
            .MaximumLength(DesignTemplateEntity.Constraints.ImageUrlMaxLength);

        RuleFor(x => x.PersonalizationTypeId)
            .GreaterThan(0).WithMessage("Vrsta personalizacije je obavezna");
    }
}
