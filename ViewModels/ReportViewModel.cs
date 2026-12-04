namespace SellerPlatform.ViewModels;

public class ReportViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal TotalRevenue { get; set; }
    public int TotalOrders { get; set; }
    public int TotalProductsSold { get; set; }
    public double AverageOrderValue { get; set; }
    public List<MonthlyRevenueViewModel> MonthlyRevenue { get; set; } = new();
    public List<TopProductViewModel> TopProducts { get; set; } = new();
    public List<OrderStatusSummary> StatusSummary { get; set; } = new();
}

public class MonthlyRevenueViewModel
{
    public string MonthLabel { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public int Orders { get; set; }
}

public class TopProductViewModel
{
    public string Title { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int QuantitySold { get; set; }
    public decimal Revenue { get; set; }
}

public class OrderStatusSummary
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
    public string BadgeClass => Status switch
    {
        "Delivered" => "success",
        "Shipping" => "primary",
        "Confirmed" => "info",
        "Pending" => "warning",
        "Failed" => "danger",
        _ => "secondary"
    };
    public string StatusLabel => Status switch
    {
        "Delivered" => "Thành công",
        "Shipping" => "Đang giao",
        "Confirmed" => "Đã xác nhận",
        "Pending" => "Chờ xác nhận",
        "Failed" => "Thất bại",
        _ => Status
    };
}
