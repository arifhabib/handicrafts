namespace Market.Application.Modules.Catalog.DesignTemplates.Commands.Create
{
    public sealed class CreateDesignTemplateCommand : IRequest<int>
    {
        public required string Name { get; set; }
        public required string ImageUrl { get; set; }
        public required int PersonalizationTypeId { get; set; }
        public bool IsEnabled { get; set; }=true;
    }
}
