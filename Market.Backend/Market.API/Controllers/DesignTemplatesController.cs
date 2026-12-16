using Market.Application.Modules.Catalog.DesignTemplates.Commands.Create;
using Market.Shared.Constants;
using Market.Application.Modules.Catalog.DesignTemplates.Commands.Delete;
using Market.Application.Modules.Catalog.DesignTemplates.Queries.GetById;
using Market.Application.Modules.Catalog.DesignTemplates.Commands.Update;
using Market.Application.Modules.Catalog.DesignTemplates.Queries.List;
using Market.Application.Modules.Catalog.DesignTemplates.Commands.Image.Upload;
namespace Market.API.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class DesignTemplatesController(ISender sender) : ControllerBase
    {
        [HttpPost]
        [Authorize(Policy =PolicyNames.Admin)]
        public async Task<ActionResult<int>> Create(CreateDesignTemplateCommand command, CancellationToken ct)
        {
            int id = await sender.Send(command, ct);
            return Created($"/DesignTemplates/{id}", new { id });
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy =PolicyNames.Admin)]
        public async Task Delete (int id, CancellationToken ct)
        {
            await sender.Send(new DeleteDesignTemplateCommand { Id = id }, ct);
        }

        [HttpGet("{id:int}")]
        [AllowAnonymous]
        public async Task<GetDesignTemplateByIdQueryDto>GetById(int id,CancellationToken ct)
        {
            return await sender.Send(new GetDesignTemplateByIdQuery { Id = id }, ct);
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy =PolicyNames.Admin)]
        public async Task Update (int id, UpdateDesignTemplateCommand command, CancellationToken ct)
        {
            command.Id=id;
            await sender.Send(command, ct);

        }
        [HttpGet]
        [AllowAnonymous]
        public async Task<PageResult<ListDesignTemplatesQueryDto>> List([FromQuery] ListDesignTemplatesQuery query, CancellationToken ct)
        {
            return await sender.Send(query, ct);
        }

        /// <summary>
        /// Uploads a motif image (multipart/form-data, field "file") and returns { imageUrl }.
        /// The form then sends that URL with Create/Update.
        /// </summary>
        [HttpPost("image")]
        [Authorize(Policy = PolicyNames.Admin)]
        [RequestSizeLimit(UploadDesignTemplateImageCommand.MaxRequestSizeBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = UploadDesignTemplateImageCommand.MaxRequestSizeBytes)]
        public async Task<UploadDesignTemplateImageCommandDto> UploadImage(IFormFile? file, CancellationToken ct)
        {
            // IFormFile stays in the API layer: the command gets plain bytes and the declared content type.
            var command = new UploadDesignTemplateImageCommand
            {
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
}
