using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("Payment")]
public class Payment
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("orderId")]
    public int? OrderId { get; set; }

    [Column("userId")]
    public int? UserId { get; set; }

    [Column("amount", TypeName = "decimal(10, 2)")]
    public decimal? Amount { get; set; }

    [StringLength(50)]
    [Column("method")]
    public string? Method { get; set; }

    [StringLength(20)]
    [Column("status")]
    public string? Status { get; set; }

    [Column("paidAt", TypeName = "datetime")]
    public DateTime? PaidAt { get; set; }

    /// <summary>
    /// Trạng thái ký quỹ gồm Held, Released, Frozen, Review, RefundPending và Refunded.
    /// </summary>
    [StringLength(20)]
    [Column("releaseStatus")]
    public string? ReleaseStatus { get; set; }

    /// <summary>
    /// Thời điểm tiền sẽ được giải ngân cho Seller (OrderDelivered + 3 ngày)
    /// </summary>
    [Column("heldUntil", TypeName = "datetime")]
    public DateTime? HeldUntil { get; set; }

    /// <summary>
    /// Thời điểm tiền thực sự được giải ngân (ProcessDueReleases xác nhận)
    /// </summary>
    [Column("releasedAt", TypeName = "datetime")]
    public DateTime? ReleasedAt { get; set; }

    [ForeignKey(nameof(OrderId))]
    public virtual OrderTable? Order { get; set; }

    [ForeignKey(nameof(UserId))]
    public virtual User? User { get; set; }
}

