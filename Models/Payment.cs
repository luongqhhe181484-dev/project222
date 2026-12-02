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

    [ForeignKey(nameof(OrderId))]
    public virtual OrderTable? Order { get; set; }

    [ForeignKey(nameof(UserId))]
    public virtual User? User { get; set; }
}

