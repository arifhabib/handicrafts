using Market.Domain.Common;
using Market.Domain.Entities.Identity;


namespace Market.Domain.Entities.Sales
{
    public class OrderStatusHistoryEntity:BaseEntity
    {
        public int OrderId { get; set; }
        public OrderEntity? Order { get; set; }
        public OrderStatusType? FromStatus { get; set; }
        public OrderStatusType ToStatus { get; set; }
        public DateTime ChangedAtUtc { get; set; }

        public int? ChangedByUserId { get; set; }
        public MarketUserEntity? ChangedByUser { get; set; }

        public string? Note { get; set; }
        public static class Constraints
        {
            public const int NoteMaxLength = 500;
        }





       

    }
}
