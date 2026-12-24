using Market.Domain.Entities.Sales;

namespace Market.Application.Modules.Sales.Orders.Queries.GetById;

public sealed class GetOrderByIdQueryDto
{
    public required int Id { get; init; }
    public required string ReferenceNumber { get; init; }
    public required GetByIdOrderQueryDtoUser User { get; init; }
    public required DateTime OrderedAtUtc { get; set; }
    public required DateTime? PaidAtUtc { get; set; }
    public required OrderStatusType Status { get; set; }
    public required decimal TotalAmount { get; set; }
    public required string? Note { get; set; }
    public required List<GetByIdOrderQueryDtoItem> Items { get; set; }

    /// <summary>Date the shop promised the order will be ready (set on confirmation).</summary>
    public required DateTime? ReadyByDate { get; set; }

    /// <summary>Reason the shop gave when it rejected the order.</summary>
    public required string? RejectionReason { get; set; }

    /// <summary>Longest production time of the personalized items (0 if none) – the earliest possible ready date is today + this.</summary>
    public required int MaxProductionDays { get; set; }

    /// <summary>Status changes, oldest first.</summary>
    public required List<GetByIdOrderQueryDtoStatusChange> StatusHistory { get; set; }
}

public sealed class GetByIdOrderQueryDtoStatusChange
{
    public required OrderStatusType? FromStatus { get; set; }
    public required OrderStatusType ToStatus { get; set; }
    public required DateTime ChangedAtUtc { get; set; }
    public required string? ChangedByName { get; set; }
    public required string? Note { get; set; }
}
public sealed class GetByIdOrderQueryDtoUser
{
    public required string UserFirstname { get; set; }
    public required string UserLastname { get; set; }
    public required string? UserAddress { get; set; }
    public required string? UserCity { get; set; }
}

public class GetByIdOrderQueryDtoItem
{
    public required int Id { get; set; }
    public required GetByIdOrderQueryDtoItemProduct Product { get; set; }
    public required decimal Quantity { get; set; }
    public required decimal UnitPrice { get; set; }
    public required decimal Subtotal { get; set; }
    public required decimal? DiscountAmount { get; set; }
    public required decimal? DiscountPercent { get; set; }
    public required decimal Total { get; set; }
    public required string? VariantLabel { get; set; }
    public required GetByIdOrderQueryDtoItemPersonalization? Personalization { get; set; }

}

public class GetByIdOrderQueryDtoItemProduct
{
    public required int ProductId { get; set; }
    public required string ProductName { get; set; }
    public required string ProductCategoryName { get; set; }

}

public class GetByIdOrderQueryDtoItemPersonalization
{
    public required int PersonalizationTypeId { get; set; }
    public required string TypeName { get; set; }
    public required string ? Text { get; set; }
    public required string? ImageUrl { get; set; }
    public required string? DesignTemplateName { get; set; }
    public required string ? DesignTemplateImageUrl { get; set; }
    public required decimal? Price { get; set; }


}
