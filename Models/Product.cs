using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("Product")]
public class Product
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm")]
    [StringLength(255)]
    [Column("title")]
    public string? Title { get; set; }

    [Column("description")]
    public string? Description { get; set; }

    [Range(0, 99999999.99, ErrorMessage = "Giá sản phẩm không hợp lệ")]
    [Column("price", TypeName = "decimal(10, 2)")]
    public decimal? Price { get; set; }

    /// <summary>
    /// Lưu đường dẫn ảnh (có thể lưu nhiều URL phân tách bằng dấu ';' hoặc JSON)
    /// </summary>
    [Column("images")]
    public string? Images { get; set; }

    [Column("categoryId")]
    public int? CategoryId { get; set; }

    [Column("sellerId")]
    public int? SellerId { get; set; }

    [Column("isAuction")]
    public bool? IsAuction { get; set; }

    [Column("auctionEndTime", TypeName = "datetime")]
    public DateTime? AuctionEndTime { get; set; }

    /// <summary>
    /// Thuộc tính hỗ trợ kiểm tra trạng thái Tạm ẩn mà không làm lệch cấu trúc bảng CloneEbayDB dùng chung
    /// </summary>
    [NotMapped]
    public bool IsHidden => !string.IsNullOrEmpty(Title) && Title.StartsWith("[ẨN] ");

    [ForeignKey(nameof(CategoryId))]
    public virtual Category? Category { get; set; }

    [ForeignKey(nameof(SellerId))]
    public virtual User? Seller { get; set; }

    public virtual ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();
    public virtual ICollection<Coupon> Coupons { get; set; } = new List<Coupon>();
    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
    public virtual ICollection<Bid> Bids { get; set; } = new List<Bid>();
}

