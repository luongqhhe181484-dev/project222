using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public interface IDashboardService
{
    Task<DashboardIndexVm> GetDashboardAsync(int sellerId);
    Task<SalesReportVm> GetSalesReportAsync(int sellerId, string period = "month", int? year = null);
    void InvalidateSellerCache(int sellerId);
}
