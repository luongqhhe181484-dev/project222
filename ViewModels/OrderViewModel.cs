namespace SellerPlatform.ViewModels;

public class OrderListViewModel
{
    public List<OrderItemViewModel> Orders { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public string? StatusFilter { get; set; }
    public string? SearchTerm { get; set; }
}

public class OrderItemViewModel
{
    public int OrderId { get; set; }
    public string BuyerName { get; set; } = string.Empty;
    public DateTime? OrderDate { get; set; }
    public decimal? TotalPrice { get; set; }
    public string Status { get; set; } = string.Empty;
    public int ItemCount { get; set; }
}

public class OrderDetailViewModel
{
    public int OrderId { get; set; }
    public string BuyerName { get; set; } = string.Empty;
    public string? BuyerEmail { get; set; }
    public DateTime? OrderDate { get; set; }
    public decimal? TotalPrice { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ShippingAddress { get; set; }
    public string? PaymentMethod { get; set; }
    public string? PaymentStatus { get; set; }
    public string? TrackingNumber { get; set; }
    public string? ShippingStatus { get; set; }
    public List<OrderProductItem> Items { get; set; } = new();
    public List<string> AllowedNextStatuses { get; set; } = new();
}

public class OrderProductItem
{
    public string ProductTitle { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal => Quantity * UnitPrice;
}

public class ShippingLabelViewModel
{
    public int OrderId { get; set; }
    public string TrackingNumber { get; set; } = string.Empty;
    public string Carrier { get; set; } = "MAVIO Express";
    public string ShippingStatus { get; set; } = "ReadyToShip";
    public DateTime? EstimatedArrival { get; set; }
    public DateTime? OrderDate { get; set; }
    public string StoreName { get; set; } = string.Empty;
    public string SellerAddress { get; set; } = string.Empty;
    public string BuyerName { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
    public string PaymentMethod { get; set; } = "COD";
    public List<OrderProductItem> Items { get; set; } = new();
}
