namespace Market.Application.Modules.Catalog.PersonalizationTypes.Queries.List;

public sealed class ListPersonalizationTypesQueryValidator : AbstractValidator<ListPersonalizationTypesQuery>
{
    public ListPersonalizationTypesQueryValidator()
    {
        RuleFor(x => x.SortBy)
            .Must(s => s is null || ListPersonalizationTypesQuery.SortColumns.Contains(s, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"Sortiranje je moguće po: {string.Join(", ", ListPersonalizationTypesQuery.SortColumns)}.");

        RuleFor(x => x.SortDirection)
            .Must(s => s is null || ListPersonalizationTypesQuery.SortDirections.Contains(s, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Smjer sortiranja može biti asc ili desc.");
    }
}
