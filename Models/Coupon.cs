using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("Coupon")]
public class Coupon
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã giảm giá")]
    [StringLength(50)]
    [Column("code")]
    public string? Code { get; set; }

    [Range(1, 100, ErrorMessage = "Phần trăm giảm từ 1% đến 100%")]
    [Column("discountPercent", TypeName = "decimal(5, 2)")]
    public decimal? DiscountPercent { get; set; }

    [Column("startDate", TypeName = "datetime")]
    public DateTime? StartDate { get; set; }

    [Column("endDate", TypeName = "datetime")]
    public DateTime? EndDate { get; set; }

    [Column("usedCount")]
    public int UsedCount { get; set; }

    [Column("maxUsage")]
    public int? MaxUsage { get; set; }

    [Column("productId")]
    public int? ProductId { get; set; }

    [ForeignKey(nameof(ProductId))]
    public virtual Product? Product { get; set; }
}

