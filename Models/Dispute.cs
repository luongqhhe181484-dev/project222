using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("Dispute")]
public class Dispute
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("orderId")]
    public int? OrderId { get; set; }

    [Column("raisedBy")]
    public int? RaisedBy { get; set; }

    [Column("description")]
    public string? Description { get; set; }

    [StringLength(20)]
    [Column("status")]
    public string? Status { get; set; }

    [Column("resolution")]
    public string? Resolution { get; set; }

    [Column("createdAt", TypeName = "datetime")]
    public DateTime? CreatedAt { get; set; }

    [Column("adminResult")]
    public string? AdminResult { get; set; }

    [Column("resolvedByAdmin")]
    public bool? ResolvedByAdmin { get; set; }

    [ForeignKey(nameof(OrderId))]
    public virtual OrderTable? Order { get; set; }

    [ForeignKey(nameof(RaisedBy))]
    public virtual User? RaisedByUser { get; set; }
}
