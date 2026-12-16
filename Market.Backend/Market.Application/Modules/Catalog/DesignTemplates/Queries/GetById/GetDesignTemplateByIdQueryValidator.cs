namespace Market.Application.Modules.Catalog.DesignTemplates.Queries.GetById;

public sealed class GetDesignTemplateByIdQueryValidator:AbstractValidator<GetDesignTemplateByIdQuery>
{
    public GetDesignTemplateByIdQueryValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Id mora biti pozitivan");
    }
}
