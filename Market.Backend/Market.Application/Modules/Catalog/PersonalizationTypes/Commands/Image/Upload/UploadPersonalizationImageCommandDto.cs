namespace Market.Application.Modules.Catalog.PersonalizationTypes.Commands.Image.Upload;

public sealed class UploadPersonalizationImageCommandDto
{
    /// <summary>Relative URL of the stored image, e.g. <c>/uploads/personalizations/{guid}.jpg</c>.</summary>
    public required string ImageUrl { get; init; }

    /// <summary>Image width in pixels, read from the file on the server.</summary>
    public required int WidthPx { get; init; }
}
