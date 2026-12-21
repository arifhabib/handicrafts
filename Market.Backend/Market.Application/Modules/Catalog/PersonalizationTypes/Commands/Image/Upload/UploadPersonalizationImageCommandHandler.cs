namespace Market.Application.Modules.Catalog.PersonalizationTypes.Commands.Image.Upload;

public sealed class UploadPersonalizationImageCommandHandler(IAppDbContext ctx, IFileStorage fileStorage)
    : IRequestHandler<UploadPersonalizationImageCommand, UploadPersonalizationImageCommandDto>
{
    /// <summary>Sub-folder of the uploads root (served as /uploads/personalizations/...).</summary>
    public const string ImagesFolder = "personalizations";

    public async Task<UploadPersonalizationImageCommandDto> Handle(UploadPersonalizationImageCommand request, CancellationToken ct)
    {
        // Size, type and file signature are checked by UploadPersonalizationImageCommandValidator.
        // Rules that need the database: missing type → 404, type without images or too small image → 409.
        var type = await ctx.PersonalizationTypes
            .FirstOrDefaultAsync(x => x.Id == request.PersonalizationTypeId, ct);

        if (type is null)
            throw new MarketNotFoundException($"Vrsta personalizacije (ID={request.PersonalizationTypeId}) nije pronađena.");

        if (!type.IsEnabled || !type.AllowsImage)
            throw new MarketBusinessRuleException("personalization.image.notAllowed",
                $"Vrsta personalizacije {type.Name} ne prima vlastite slike.");

        // The browser also checks the width, but the client can be bypassed – the server decides.
        var width = ImageDimensions.GetWidth(request.Content);
        if (width is null)
            throw new MarketBusinessRuleException("personalization.image.unreadable",
                "Nije moguće pročitati dimenzije slike. Pokušajte s drugom slikom.");

        if (type.MinImageWidthPx is not null && width < type.MinImageWidthPx)
            throw new MarketBusinessRuleException("personalization.image.tooSmall",
                $"Slika je široka {width} px, a za {type.Name} treba najmanje {type.MinImageWidthPx} px. Pošaljite veću sliku da izrada bude kvalitetna.");

        // The extension comes from the detected signature, never from the client's file name.
        var contentType = ImageFileSignature.DetectContentType(request.Content)!;
        var extension = ImageFileSignature.GetFileExtension(contentType);

        await using var content = new MemoryStream(request.Content, writable: false);
        var imageUrl = await fileStorage.SaveAsync(content, ImagesFolder, extension, ct);

        return new UploadPersonalizationImageCommandDto { ImageUrl = imageUrl, WidthPx = width.Value };
    }
}
