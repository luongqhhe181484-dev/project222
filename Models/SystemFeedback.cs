using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("SystemFeedback")]
public class SystemFeedback
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("sellerId")]
    public int SellerId { get; set; }

    [Required]
    [StringLength(200)]
    [Column("title")]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [Column("category")]
    public string Category { get; set; } = "Góp ý chung";

    [Required]
    [Column("content")]
    public string Content { get; set; } = string.Empty;

    [StringLength(30)]
    [Column("status")]
    public string Status { get; set; } = "Submitted";

    [Column("createdAt", TypeName = "datetime")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(SellerId))]
    public virtual User? Seller { get; set; }
}
