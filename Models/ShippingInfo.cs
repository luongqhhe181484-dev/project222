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

    [ForeignKey(nameof(OrderId))]
    public virtual OrderTable? Order { get; set; }
}

