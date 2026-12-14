using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;

namespace SellerPlatform.Services;

// Nhiều bản sao ứng dụng có thể cùng thấy một yêu cầu. OrderService kiểm tra lại
// trạng thái và thời hạn bên trong giao dịch trước khi xử lý.
public sealed class CancellationExpiryService(IServiceScopeFactory scopes,
    ILogger<CancellationExpiryService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<CloneEbayDbContext>();
                var orders = scope.ServiceProvider.GetRequiredService<OrderService>();
                var cutoff = DateTimeOffset.UtcNow.AddDays(-3);
                var expired = await db.ShippingInfos.AsNoTracking()
                    .Where(s => s.CancellationStatus == "Requested" && s.CancellationRequestedAt <= cutoff
                        && s.OrderId != null && s.SellerId != null)
                    .Select(s => new { s.OrderId, s.SellerId }).ToListAsync(stoppingToken);
                foreach (var request in expired)
                {
                    stoppingToken.ThrowIfCancellationRequested();
                    await orders.ResolveCancellationAsync(request.OrderId!.Value, request.SellerId!.Value, null);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Không thể xử lý yêu cầu hủy đơn hết hạn.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
