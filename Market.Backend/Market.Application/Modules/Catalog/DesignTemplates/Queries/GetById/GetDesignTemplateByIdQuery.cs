
namespace Market.Application.Modules.Catalog.DesignTemplates.Queries.GetById;

    public sealed class GetDesignTemplateByIdQuery:IRequest<GetDesignTemplateByIdQueryDto>
    {
    public int Id { get; set; }
    }

