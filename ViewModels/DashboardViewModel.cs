namespace SellerPlatform.ViewModels;

public class DashboardViewModel
{
    public decimal MonthlyRevenue { get; set; }
    public int TotalOrders { get; set; }
    public int ActiveProducts { get; set; }
    public double AverageRating { get; set; }
    public List<RecentOrderViewModel> RecentOrders { get; set; } = new();
    public List<DailyRevenueViewModel> WeeklyRevenue { get; set; } = new();
    public int PendingOrders { get; set; }
    public int LowStockCount { get; set; }
}

public class RecentOrderViewModel
{
    public int OrderId { get; set; }
    public string BuyerName { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
}

public class DailyRevenueViewModel
{
    public string Date { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
