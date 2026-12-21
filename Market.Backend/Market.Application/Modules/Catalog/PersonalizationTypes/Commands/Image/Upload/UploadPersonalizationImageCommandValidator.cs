namespace Market.Application.Modules.Catalog.PersonalizationTypes.Commands.Image.Upload;

/// <summary>
/// Format checks only (400). Whether the type exists, accepts images and how wide the image must be
/// needs the database, so the handler checks that.
/// </summary>
public sealed class UploadPersonalizationImageCommandValidator : AbstractValidator<UploadPersonalizationImageCommand>
{
    /// <summary>Name of the multipart form field; errors are reported on it.</summary>
    private const string FileFieldName = "File";

    public UploadPersonalizationImageCommandValidator()
    {
        RuleFor(x => x.PersonalizationTypeId)
            .GreaterThan(0).WithMessage("Neispravna vrsta personalizacije.");

        RuleFor(x => x.Content)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Odaberite sliku.")
            .Must(content => content.Length <= UploadPersonalizationImageCommand.MaxFileSizeBytes)
                .WithMessage("Slika može imati najviše 5 MB.")
            .OverridePropertyName(FileFieldName);

        RuleFor(x => x.ContentType)
            .Must(IsSupportedContentType)
                .WithMessage("Dozvoljeni formati slike su JPEG, PNG i WEBP.")
            .OverridePropertyName(FileFieldName);

        // The declared type is chosen by the client; the first bytes of the file must confirm it.
        RuleFor(x => x)
            .Must(x => string.Equals(ImageFileSignature.DetectContentType(x.Content), x.ContentType, StringComparison.OrdinalIgnoreCase))
                .WithMessage("Sadržaj fajla nije ispravna JPEG, PNG ili WEBP slika.")
            .OverridePropertyName(FileFieldName)
            .When(x => x.Content.Length > 0 && IsSupportedContentType(x.ContentType));
    }

    private static bool IsSupportedContentType(string contentType)
    {
        return ImageFileSignature.SupportedContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase);
    }
}
