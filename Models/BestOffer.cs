using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("BestOffer")]
public class BestOffer
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("productId")]
    public int? ProductId { get; set; }

    [Column("buyerId")]
    public int? BuyerId { get; set; }

    [Column("offerAmount", TypeName = "decimal(10,2)")]
    public decimal? OfferAmount { get; set; }

    /// <summary>
    /// Trạng thái: Pending | Accepted | Declined | Countered | Expired
    /// </summary>
    [StringLength(20)]
    [Column("status")]
    public string? Status { get; set; } = "Pending";

    /// <summary>
    /// Giá Seller đề nghị lại (Counteroffer)
    /// </summary>
    [Column("counterAmount", TypeName = "decimal(10,2)")]
    public decimal? CounterAmount { get; set; }

    [StringLength(500)]
    [Column("buyerNote")]
    public string? BuyerNote { get; set; }

    [StringLength(500)]
    [Column("sellerNote")]
    public string? SellerNote { get; set; }

    [Column("createdAt", TypeName = "datetime")]
    public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Offer hết hạn sau 48 giờ nếu seller không phản hồi
    /// </summary>
    [Column("expiresAt", TypeName = "datetime")]
    public DateTime? ExpiresAt { get; set; }

    [Column("respondedAt", TypeName = "datetime")]
    public DateTime? RespondedAt { get; set; }

    [ForeignKey(nameof(ProductId))]
    public virtual Product? Product { get; set; }

    [ForeignKey(nameof(BuyerId))]
    public virtual User? Buyer { get; set; }

    [NotMapped]
    public bool IsExpired => ExpiresAt.HasValue && ExpiresAt.Value < DateTime.UtcNow && Status == "Pending";
}
