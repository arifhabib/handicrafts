using Market.Domain.Common;

namespace Market.Domain.Entities.Catalog;

/// <summary>
/// A kind of personalization the shop offers (e.g. copper engraving, T-shirt print, mug print).
/// Holds the price, production time and what the customer may add (text and/or image).
/// </summary>
public class PersonalizationTypeEntity : BaseEntity
{
    /// <summary>Name shown to customers, e.g. "Bakrorez".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Optional short description of the personalization.</summary>
    public string? Description { get; set; }

    /// <summary>Price of one personalized item in KM (base currency).</summary>
    public decimal PriceKm { get; set; }

    /// <summary>How many working days the shop needs to make the item.</summary>
    public int ProductionDays { get; set; }

    /// <summary>Whether the customer may add their own text.</summary>
    public bool AllowsText { get; set; }

    /// <summary>Whether the customer may upload their own image.</summary>
    public bool AllowsImage { get; set; }

    /// <summary>Maximum text length; set only when <see cref="AllowsText"/> is true.</summary>
    public int? MaxTextLength { get; set; }

    /// <summary>Minimum image width in pixels; set only when <see cref="AllowsImage"/> is true.</summary>
    public int? MinImageWidthPx { get; set; }

    /// <summary>Disabled types are hidden from customers but kept for existing orders.</summary>
    public bool IsEnabled { get; set; }

    /// <summary>
    /// Single source of truth for constraints, used in validators and EF configuration.
    /// </summary>
    public static class Constraints
    {
        public const int NameMaxLength = 100;
        public const int DescriptionMaxLength = 500;
        public const decimal PriceMin = 0.01m;
        public const decimal PriceMax = 10000m;
        public const int ProductionDaysMin = 1;
        public const int ProductionDaysMax = 60;
        public const int MaxTextLengthMin = 1;
        public const int MaxTextLengthMax = 200;
        public const int MinImageWidthMin = 100;
        public const int MinImageWidthMax = 10000;
    }
}
