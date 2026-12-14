using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("OrderStatusHistory")]
public class OrderStatusChange
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int SellerId { get; set; }
    [MaxLength(20)] public string FromStatus { get; set; } = "";
    [MaxLength(20)] public string ToStatus { get; set; } = "";
    [MaxLength(200)] public string? Description { get; set; }
    [MaxLength(500)] public string? Note { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
    public DateTimeOffset? BuyerReadAt { get; set; }

    public OrderTable Order { get; set; } = null!;
    public User Seller { get; set; } = null!;
}
