namespace Market.Application.Modules.Catalog.PersonalizationTypes;

/// <summary>
/// Validation rules shared by the create and update commands, so both check the same things.
/// </summary>
public interface IPersonalizationTypeInput
{
    string Name { get; }
    string? Description { get; }
    decimal PriceKm { get; }
    int ProductionDays { get; }
    bool AllowsText { get; }
    bool AllowsImage { get; }
    int? MaxTextLength { get; }
    int? MinImageWidthPx { get; }
}

public static class PersonalizationTypeRules
{
    public static void Apply<T>(AbstractValidator<T> v) where T : IPersonalizationTypeInput
    {
        const int nameMax = PersonalizationTypeEntity.Constraints.NameMaxLength;
        const int descMax = PersonalizationTypeEntity.Constraints.DescriptionMaxLength;
        const decimal priceMin = PersonalizationTypeEntity.Constraints.PriceMin;
        const decimal priceMax = PersonalizationTypeEntity.Constraints.PriceMax;
        const int daysMin = PersonalizationTypeEntity.Constraints.ProductionDaysMin;
        const int daysMax = PersonalizationTypeEntity.Constraints.ProductionDaysMax;
        const int textMin = PersonalizationTypeEntity.Constraints.MaxTextLengthMin;
        const int textMax = PersonalizationTypeEntity.Constraints.MaxTextLengthMax;
        const int widthMin = PersonalizationTypeEntity.Constraints.MinImageWidthMin;
        const int widthMax = PersonalizationTypeEntity.Constraints.MinImageWidthMax;

        v.RuleFor(x => x.Name)
            .Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Naziv je obavezan.")
            .MaximumLength(nameMax).WithMessage($"Naziv može imati najviše {nameMax} znakova.");

        v.RuleFor(x => x.Description)
            .MaximumLength(descMax).WithMessage($"Opis može imati najviše {descMax} znakova.");

        v.RuleFor(x => x.PriceKm)
            .InclusiveBetween(priceMin, priceMax).WithMessage($"Cijena mora biti između {priceMin} i {priceMax} KM.")
            .PrecisionScale(18, 2, true).WithMessage("Cijena može imati najviše 2 decimale.");

        v.RuleFor(x => x.ProductionDays)
            .InclusiveBetween(daysMin, daysMax).WithMessage($"Rok izrade mora biti između {daysMin} i {daysMax} dana.");

        // A personalization without text and without an image makes no sense.
        v.RuleFor(x => x)
            .Must(x => x.AllowsText || x.AllowsImage)
            .OverridePropertyName("AllowsText")
            .WithMessage("Vrsta personalizacije mora dozvoliti tekst, sliku ili oboje.");

        v.When(x => x.AllowsText, () =>
        {
            v.RuleFor(x => x.MaxTextLength)
                .NotNull().WithMessage("Maksimalna dužina teksta je obavezna kada je tekst dozvoljen.")
                .InclusiveBetween(textMin, textMax).WithMessage($"Maksimalna dužina teksta mora biti između {textMin} i {textMax}.");
        });

        v.When(x => x.AllowsImage, () =>
        {
            v.RuleFor(x => x.MinImageWidthPx)
                .NotNull().WithMessage("Minimalna širina slike je obavezna kada je slika dozvoljena.")
                .InclusiveBetween(widthMin, widthMax).WithMessage($"Minimalna širina slike mora biti između {widthMin} i {widthMax} px.");
        });
    }
}
