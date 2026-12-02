using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("Store")]
public class Store
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("sellerId")]
    public int? SellerId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên cửa hàng")]
    [StringLength(100)]
    [Column("storeName")]
    public string? StoreName { get; set; }

    [Column("description")]
    public string? Description { get; set; }

    [Column("bannerImageURL")]
    public string? BannerImageUrl { get; set; }

    [ForeignKey(nameof(SellerId))]
    public virtual User? Seller { get; set; }
}

