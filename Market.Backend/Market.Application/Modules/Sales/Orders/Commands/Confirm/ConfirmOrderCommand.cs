using Market.Domain.Entities.Sales;
namespace Market.Application.Modules.Sales.Orders.Commands.Confirm
{
    public class ConfirmOrderCommand:IRequest
    {
        [JsonIgnore]
        public int Id { get; set; }
        public DateTime ReadyByDate { get; set; }
        public string? Note { get; set; }
    }
}
