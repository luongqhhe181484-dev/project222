using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("ReturnRequest")]
public class ReturnRequest
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("orderId")]
    public int? OrderId { get; set; }

    [Column("userId")]
    public int? UserId { get; set; }

    public int? SellerId { get; set; }
    [MaxLength(100)] public string? TrackingNumber { get; set; }
    [MaxLength(500)] public string? ReturnAddress { get; set; }

    [Column("reason")]
    public string? Reason { get; set; }

    [StringLength(20)]
    [Column("status")]
    public string? Status { get; set; }

    [Column("createdAt", TypeName = "datetime")]
    public DateTime? CreatedAt { get; set; }

    [ForeignKey(nameof(OrderId))]
    public virtual OrderTable? Order { get; set; }

    [ForeignKey(nameof(UserId))]
    public virtual User? User { get; set; }
}

