namespace Market.Application.Modules.Catalog.DesignTemplates.Commands.Image.Upload;

public sealed class UploadDesignTemplateImageCommandHandler(IFileStorage fileStorage)
    : IRequestHandler<UploadDesignTemplateImageCommand, UploadDesignTemplateImageCommandDto>
{
    /// <summary>Sub-folder of the uploads root (served as /uploads/design-templates/...).</summary>
    public const string ImagesFolder = "design-templates";

    public async Task<UploadDesignTemplateImageCommandDto> Handle(UploadDesignTemplateImageCommand request, CancellationToken ct)
    {
        // Size, type and file signature are checked by UploadDesignTemplateImageCommandValidator.
        // The extension comes from the detected signature, never from the client's file name.
        var contentType = ImageFileSignature.DetectContentType(request.Content)!;
        var extension = ImageFileSignature.GetFileExtension(contentType);

        await using var content = new MemoryStream(request.Content, writable: false);
        var imageUrl = await fileStorage.SaveAsync(content, ImagesFolder, extension, ct);

        return new UploadDesignTemplateImageCommandDto { ImageUrl = imageUrl };
    }
}
