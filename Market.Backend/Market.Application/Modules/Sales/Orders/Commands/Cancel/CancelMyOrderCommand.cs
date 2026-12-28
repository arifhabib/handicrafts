namespace Market.Application.Modules.Sales.Orders.Commands.Cancel;

public class CancelMyOrderCommand : IRequest
{
    [JsonIgnore]
    public int Id { get; set; }

}
