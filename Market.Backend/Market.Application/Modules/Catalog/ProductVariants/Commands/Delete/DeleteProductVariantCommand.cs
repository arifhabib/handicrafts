namespace Market.Application.Modules.Catalog.ProductVariants.Commands.Delete;

public sealed class DeleteProductVariantCommand : IRequest<Unit>
{
    public required int Id { get; set; }
}
