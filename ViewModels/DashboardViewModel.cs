namespace SellerPlatform.ViewModels;

public class DashboardViewModel
{
    public decimal RevenueThisMonth { get; set; }
    public int OrderCountThisMonth { get; set; }
    public int ProductCount { get; set; }
    public double AverageRating { get; set; }
    public List<RecentOrderRow> RecentOrders { get; set; } = new();
}

public class RecentOrderRow
{
    public int OrderId { get; set; }
    public string? ProductTitle { get; set; }
    public string? BuyerName { get; set; }
    public int? Quantity { get; set; }
    public decimal? UnitPrice { get; set; }
    public DateTime? OrderDate { get; set; }
    public string? Status { get; set; }
}
