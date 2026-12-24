using System;
using System.Collections.Generic;
using System.Text;

namespace Market.Application.Modules.Sales.Orders.Commands.Reject
{
    public class RejectOrderCommand:IRequest
    {
        [JsonIgnore]
        public int Id { get; set; }
        public string Reason { get; set; }
    }
}
