using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using SellerPlatform.Services;

namespace SellerPlatform.Controllers;

[ApiController]
[Route("api/shipping/events")]
public class ShippingEventsController(OrderService orders, IConfiguration configuration) : ControllerBase
{
    public record ShipmentEvent(
        [Required, StringLength(100)] string TrackingNumber,
        [Required, StringLength(20)] string Status);

    // Cổng tùy chọn cho bộ mô phỏng vận chuyển. Xác thực độc lập với cookie đăng nhập.
    [HttpPost]
    [RequestSizeLimit(4096)]
    public async Task<IActionResult> Post(ShipmentEvent update,
        [FromHeader(Name = "X-Shipping-Timestamp")] string? timestamp,
        [FromHeader(Name = "X-Shipping-Signature")] string? signature)
    {
        var key = configuration["Shipping:WebhookSecret"];
        if (string.IsNullOrWhiteSpace(key) || key.Length < 32) return NotFound();
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (!long.TryParse(timestamp, out var sent) || sent < now - 300 || sent > now + 300 ||
            signature?.Length != 64 || !signature.All(Uri.IsHexDigit)) return Unauthorized();

        var payload = $"{timestamp}\n{update.TrackingNumber}\n{update.Status}";
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(payload));
        if (!CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(signature))) return Unauthorized();

        var result = await orders.TrackAsync(update.TrackingNumber, update.Status);
        return result.Outcome switch
        {
            OrderActionOutcome.NotFound => NotFound(),
            OrderActionOutcome.Changed or OrderActionOutcome.Unchanged => NoContent(),
            _ => Conflict(new { error = result.Message })
        };
    }
}
