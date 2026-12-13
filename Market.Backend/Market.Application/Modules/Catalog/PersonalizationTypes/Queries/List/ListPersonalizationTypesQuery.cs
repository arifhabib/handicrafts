namespace Market.Application.Modules.Catalog.PersonalizationTypes.Queries.List;

public sealed class ListPersonalizationTypesQuery : BasePagedQuery<ListPersonalizationTypesQueryDto>
{
    /// <summary>Filter by part of the name.</summary>
    public string? Search { get; init; }

    /// <summary><c>true</c>: only enabled, <c>false</c>: only disabled, empty: all.</summary>
    public bool? OnlyEnabled { get; init; }

    /// <summary>Column to sort by: name, priceKm, productionDays (default: name).</summary>
    public string? SortBy { get; init; }

    /// <summary>Sort direction: asc or desc (default: asc).</summary>
    public string? SortDirection { get; init; }

    public static readonly string[] SortColumns = ["name", "priceKm", "productionDays"];
    public static readonly string[] SortDirections = ["asc", "desc"];
}
