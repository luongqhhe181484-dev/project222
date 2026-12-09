using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("Review")]
public class Review
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("productId")]
    public int? ProductId { get; set; }

    [Column("reviewerId")]
    public int? ReviewerId { get; set; }

    [Range(1, 5)]
    [Column("rating")]
    public int? Rating { get; set; }

    [Column("comment")]
    public string? Comment { get; set; }

    [Column("createdAt", TypeName = "datetime")]
    public DateTime? CreatedAt { get; set; }

    [Column("sellerReply")]
    public string? SellerReply { get; set; }

    [Column("repliedAt", TypeName = "datetime")]
    public DateTime? RepliedAt { get; set; }

    [ForeignKey(nameof(ProductId))]
    public virtual Product? Product { get; set; }

    [ForeignKey(nameof(ReviewerId))]
    public virtual User? Reviewer { get; set; }
}

