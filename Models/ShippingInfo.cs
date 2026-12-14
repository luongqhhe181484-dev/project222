using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("ShippingInfo")]
public class ShippingInfo
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("orderId")]
    public int? OrderId { get; set; }

    [Column("sellerId")]
    public int? SellerId { get; set; }

    [StringLength(100)]
    [Column("carrier")]
    public string? Carrier { get; set; }

    [StringLength(100)]
    [Column("trackingNumber")]
    public string? TrackingNumber { get; set; }

    [StringLength(50)]
    [Column("status")]
    public string? Status { get; set; }

    [Column("estimatedArrival", TypeName = "datetime")]
    public DateTime? EstimatedArrival { get; set; }

    public DateTimeOffset? DeliveredAt { get; set; }
    // Checkout chọn tuyến. Chỉ lưu địa chỉ của chặng mà shop được phép gửi tới.
    [MaxLength(20)] public string? Route { get; set; }
    [MaxLength(500)] public string? LabelAddress { get; set; }
    [MaxLength(100)] public string? LabelRecipient { get; set; }
    [MaxLength(20)] public string? LabelPhone { get; set; }
    public bool? LocalPickup { get; set; }
    [MaxLength(6)] public string? PickupCode { get; set; }
    public int? PickupAttempts { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal? ShippingFee { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal? ShippingDiscount { get; set; }
    public int? ReturnDays { get; set; }
    public DateTimeOffset? CancellationRequestedAt { get; set; }
    [MaxLength(20)] public string? CancellationStatus { get; set; }
    [MaxLength(40)] public string? CancellationReason { get; set; }

    [ForeignKey(nameof(OrderId))]
    public virtual OrderTable? Order { get; set; }
}

