namespace Market.Application.Modules.Sales.Orders.Commands.Create;

public class CreateOrderCommand : IRequest<int>
{
    public string? Note { get; set; }

    public List<CreateOrderCommandItem> Items { get; set; } = [];
}

public class CreateOrderCommandItem
{
    public int ProductId { get; set; }
    public decimal Quantity { get; set; }

    public int? ProductVariantId { get; set; }
    public int? PersonalizationTypeId { get; set; }
    public string? PersonalizationText  { get; set; }
    public string? PersonalizationImageUrl { get; set; }
    public int? DesignTemplateId { get; set; }
}