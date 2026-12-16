namespace Market.Application.Modules.Catalog.DesignTemplates.Commands.Image.Upload;

/// <summary>
/// Uploads a design template image and returns its URL.
/// The image is uploaded BEFORE the template is saved (the form needs the URL),
/// so this command is not tied to a template Id – the URL is then sent with Create/Update.
/// Same rules as UploadProductImageCommand: max 2 MB, JPEG/PNG/WEBP, file signature checked.
/// </summary>
public sealed class UploadDesignTemplateImageCommand : IRequest<UploadDesignTemplateImageCommandDto>
{
    /// <summary>Largest accepted image: 2 MB.</summary>
    public const int MaxFileSizeBytes = 2 * 1024 * 1024;

    /// <summary>Request size limit: the image plus multipart headers and boundaries.</summary>
    public const int MaxRequestSizeBytes = MaxFileSizeBytes + 64 * 1024;

    /// <summary>File content; empty when the client did not send a file.</summary>
    public byte[] Content { get; init; } = [];

    /// <summary>Content type declared by the client; it must match the file signature.</summary>
    public string ContentType { get; init; } = string.Empty;
}
