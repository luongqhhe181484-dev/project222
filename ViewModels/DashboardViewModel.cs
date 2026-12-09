namespace SellerPlatform.ViewModels;

public class DashboardStatsVm
{
    public decimal CurrentMonthRevenue { get; set; }
    public int TotalOrders { get; set; }
    public int DeliveredOrders { get; set; }
    public int PendingOrders { get; set; }
    public int TotalProducts { get; set; }
    public int LowStockProducts { get; set; }
    public decimal AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public int OpenDisputes { get; set; }
}

public class RecentOrderVm
{
    public int OrderId { get; set; }
    public DateTime? OrderDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal SellerAmount { get; set; }
}

public class DashboardIndexVm
{
    public DashboardStatsVm Stats { get; set; } = new();
    public List<RecentOrderVm> RecentOrders { get; set; } = new();
}

public class SalesPeriodRowVm
{
    public string Label { get; set; } = string.Empty;
    public int DeliveredOrders { get; set; }
    public decimal Revenue { get; set; }
}

public class TopProductVm
{
    public int ProductId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int QuantitySold { get; set; }
    public decimal Revenue { get; set; }
}

public class SalesReportVm
{
    public string Period { get; set; } = "month";
    public int SelectedYear { get; set; } = DateTime.UtcNow.Year;
    public List<int> AvailableYears { get; set; } = new();
    public decimal TotalRevenue { get; set; }
    public int TotalDeliveredOrders { get; set; }
    public decimal AverageOrderValue => TotalDeliveredOrders > 0 ? Math.Round(TotalRevenue / TotalDeliveredOrders, 0) : 0m;
    public List<SalesPeriodRowVm> Rows { get; set; } = new();
    public List<TopProductVm> TopProducts { get; set; } = new();
}
