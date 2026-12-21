using Market.Application.Modules.Catalog.PersonalizationTypes.Commands.Create;
using Market.Application.Modules.Catalog.PersonalizationTypes.Commands.Delete;
using Market.Application.Modules.Catalog.PersonalizationTypes.Commands.Image.Upload;
using Market.Application.Modules.Catalog.PersonalizationTypes.Commands.Update;
using Market.Application.Modules.Catalog.PersonalizationTypes.Queries.GetById;
using Market.Application.Modules.Catalog.PersonalizationTypes.Queries.List;
using Market.Shared.Constants;

namespace Market.API.Controllers;

[ApiController]
[Route("[controller]")]
public class PersonalizationTypesController(ISender sender) : ControllerBase
{
    [HttpPost]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task<ActionResult<int>> Create(CreatePersonalizationTypeCommand command, CancellationToken ct)
    {
        int id = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id }, new { id });
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task Update(int id, UpdatePersonalizationTypeCommand command, CancellationToken ct)
    {
        // ID from the route takes precedence
        command.Id = id;
        await sender.Send(command, ct);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task Delete(int id, CancellationToken ct)
    {
        await sender.Send(new DeletePersonalizationTypeCommand { Id = id }, ct);
    }

    // Customers will see personalization types in the designer (#9), so reading is public.
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<GetPersonalizationTypeByIdQueryDto> GetById(int id, CancellationToken ct)
    {
        return await sender.Send(new GetPersonalizationTypeByIdQuery { Id = id }, ct);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<PageResult<ListPersonalizationTypesQueryDto>> List([FromQuery] ListPersonalizationTypesQuery query, CancellationToken ct)
    {
        return await sender.Send(query, ct);
    }

    /// <summary>
    /// The customer's own image for the designer (multipart/form-data, field "file") → { imageUrl, widthPx }.
    /// No [AllowAnonymous]: the fallback policy requires a signed-in user, so anonymous visitors cannot fill the disk.
    /// </summary>
    [HttpPost("{id:int}/image")]
    [RequestSizeLimit(UploadPersonalizationImageCommand.MaxRequestSizeBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = UploadPersonalizationImageCommand.MaxRequestSizeBytes)]
    public async Task<UploadPersonalizationImageCommandDto> UploadImage(int id, IFormFile? file, CancellationToken ct)
    {
        // IFormFile stays in the API layer: the command gets plain bytes and the declared content type.
        var command = new UploadPersonalizationImageCommand
        {
            PersonalizationTypeId = id,
            Content = file is null ? [] : await ReadAllBytesAsync(file, ct),
            ContentType = file?.ContentType ?? string.Empty
        };

        return await sender.Send(command, ct);
    }

    private static async Task<byte[]> ReadAllBytesAsync(IFormFile file, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }
}
