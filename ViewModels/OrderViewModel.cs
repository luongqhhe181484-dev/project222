using SellerPlatform.Models;

namespace SellerPlatform.ViewModels;

public class OrderListViewModel
{
    public List<OrderItemViewModel> Orders { get; init; } = [];
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public int TotalCount { get; init; }
    public string? StatusFilter { get; init; }
    public string? SearchTerm { get; init; }
    public int OutOfStockCancellations { get; init; }
}

public class OrderItemViewModel
{
    public int OrderId { get; init; }
    public string BuyerName { get; init; } = "";
    public DateTime? OrderDate { get; init; }
    public decimal? TotalPrice { get; init; }
    public string Status { get; init; } = "";
    public int ItemCount { get; init; }
    public bool CancellationPending { get; init; }
    public bool ReturnPending { get; init; }
    public string? TrackingNumber { get; init; }
}

public class OrderDetailViewModel
{
    public int OrderId { get; init; }
    public string BuyerName { get; init; } = "";
    public int SellerId { get; init; }
    public string? SellerName { get; init; }
    public string? BuyerEmail { get; init; }
    public string? Recipient { get; init; }
    public string? Phone { get; init; }
    public string? ShippingAddress { get; init; }
    public DateTime? OrderDate { get; init; }
    public decimal? TotalPrice { get; init; }
    public string Status { get; init; } = "";
    public string? PaymentMethod { get; init; }
    public string? PaymentStatus { get; init; }
    public string? TrackingNumber { get; init; }
    public string? Carrier { get; init; }
    public List<OrderProductItem> Items { get; init; } = [];
    public List<OrderHistoryEntry> History { get; init; } = [];

    public bool Pickup { get; init; }
    public string? Route { get; init; }
    public string? Center => Route switch
    {
        "International" => "Kho trung chuyá»ƒn quá»‘c táº¿",
        "Authentication" => "Trung tÃ¢m kiá»ƒm Ä‘á»‹nh",
        _ => null
    };
    public bool WaitingForCenter => Center != null && Status is FulfillmentStatus.HandedOver
        or FulfillmentStatus.AtHub or FulfillmentStatus.Inspecting or FulfillmentStatus.Shipping;
    public bool IsComplete => Status == FulfillmentStatus.Delivered && RefundStatus == "Released" && ReturnStatus == null;
    public string? PickupCode { get; init; }
    public DateTime? EstimatedArrival { get; init; }
    public decimal? ShippingFee { get; init; }
    public decimal? ShippingDiscount { get; init; }
    public string? FulfillmentBlock { get; init; }
    public bool CancellationPending { get; init; }
    public DateTimeOffset? RespondBy { get; init; }
    public string? CancellationReason { get; init; }
    public bool CanRequestCancellation { get; init; }
    public bool CanCancel { get; init; }
    public bool CanCancelUnpaid { get; init; }
    public bool CanReturn { get; init; }
    public bool CanChangeMind { get; init; }
    public string? ReturnStatus { get; init; }
    public string? ReturnReason { get; init; }
    public string? ReturnTrackingNumber { get; init; }
    public string? ReturnAddress { get; init; }
    public string? RefundStatus { get; init; }
    public bool HasDeliveryAddress { get; init; }
    public bool CanPrepareLabel => !Pickup && HasDeliveryAddress && FulfillmentBlock == null
        && FulfillmentStatus.HasLabel(Status);
    public bool CanPrint => CanPrepareLabel && !string.IsNullOrWhiteSpace(TrackingNumber);
}

public class OrderProductItem
{
    public string ProductTitle { get; init; } = "";
    public string? ImageUrl { get; init; }
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal Subtotal => Quantity * UnitPrice;
}

public class OrderHistoryEntry
{
    public int Id { get; init; }
    public bool Unread { get; init; }
    public int OrderId { get; init; }
    public int SellerId { get; init; }
    public string? Description { get; init; }
    public string FromStatus { get; init; } = "";
    public string ToStatus { get; init; } = "";
    public string? Note { get; init; }
    public DateTimeOffset ChangedAt { get; init; }
    public string LocalTime => ChangedAt.ToOffset(TimeSpan.FromHours(7)).ToString("HH:mm Â· dd/MM/yyyy");
}

public record BuyerOrderUpdates(List<OrderDetailViewModel> Orders, int Page, int TotalPages);
