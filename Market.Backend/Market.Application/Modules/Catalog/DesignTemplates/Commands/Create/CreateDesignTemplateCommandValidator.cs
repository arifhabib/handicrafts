namespace Market.Application.Modules.Catalog.DesignTemplates.Commands.Create;

    public sealed class CreateDesignTemplateCommandValidator : AbstractValidator<CreateDesignTemplateCommand>
    {
        public CreateDesignTemplateCommandValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Naziv je obavezan.")
                .MaximumLength(DesignTemplateEntity.Constraints.NameMaxLength);

            RuleFor(x => x.ImageUrl)
                .NotEmpty().WithMessage("Slika je obavezna.")
                .MaximumLength(DesignTemplateEntity.Constraints.ImageUrlMaxLength);

            RuleFor(x => x.PersonalizationTypeId)
                .GreaterThan(0).WithMessage("Vrsta personalzacije je obavezna.");
        }
    }

