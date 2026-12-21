namespace Market.Application.Modules.Catalog.PersonalizationTypes.Commands.Image.Upload;

/// <summary>
/// A customer uploads their own image (photo, logo) for a personalized product in the designer.
/// The image is tied to a personalization type, because the type decides whether images are allowed
/// and how wide they must be (e.g. copper engraving needs at least 1000 px).
/// Returns the image URL; the designer keeps it in the cart and the order item stores it (#11).
/// </summary>
public sealed class UploadPersonalizationImageCommand : IRequest<UploadPersonalizationImageCommandDto>
{
    /// <summary>Largest accepted image: 5 MB (phone photos are larger than shop images).</summary>
    public const int MaxFileSizeBytes = 5 * 1024 * 1024;

    /// <summary>Request size limit: the image plus multipart headers and boundaries.</summary>
    public const int MaxRequestSizeBytes = MaxFileSizeBytes + 64 * 1024;

    /// <summary>Personalization type from the route (/PersonalizationTypes/{id}/image).</summary>
    public int PersonalizationTypeId { get; set; }

    /// <summary>File content; empty when the client did not send a file.</summary>
    public byte[] Content { get; init; } = [];

    /// <summary>Content type declared by the client; it must match the file signature.</summary>
    public string ContentType { get; init; } = string.Empty;
}
