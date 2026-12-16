namespace Market.Application.Modules.Catalog.DesignTemplates.Commands.Image.Upload;

public sealed class UploadDesignTemplateImageCommandDto
{
    /// <summary>Relative URL of the stored image, e.g. <c>/uploads/design-templates/{guid}.png</c>.</summary>
    public required string ImageUrl { get; init; }
}
