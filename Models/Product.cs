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
    /// Giá khởi điểm đấu giá (chỉ dùng khi IsAuction = true)
    /// </summary>
    [Column("startPrice", TypeName = "decimal(10,2)")]
    public decimal? StartPrice { get; set; }

    /// <summary>
    /// Giá sàn bí mật — đấu giá không hợp lệ nếu giá thắng thấp hơn mức này
    /// </summary>
    [Column("reservePrice", TypeName = "decimal(10,2)")]
    public decimal? ReservePrice { get; set; }

    /// <summary>
    /// Cho phép người mua gửi giá đề nghị (Best Offer / Trả giá)
    /// </summary>
    [Column("allowBestOffer")]
    public bool? AllowBestOffer { get; set; }

    /// <summary>
    /// Tự động từ chối offer thấp hơn X% giá niêm yết (null = không tự động từ chối)
    /// </summary>
    [Column("minOfferPercent")]
    public int? MinOfferPercent { get; set; }

    /// <summary>
    /// Thời điểm đăng bán (null = đăng ngay, tương lai = hẹn lịch)
    /// </summary>
    [Column("publishAt", TypeName = "datetime")]
    public DateTime? PublishAt { get; set; }

    [NotMapped]
    public bool IsHidden => !string.IsNullOrEmpty(Title) && Title.StartsWith("[ẨN] ");

    [NotMapped]
    public bool IsScheduled => PublishAt.HasValue && PublishAt.Value > DateTime.UtcNow;

    /// <summary>
    /// Loại tin đăng: BuyItNow | Auction | BestOffer
    /// </summary>
    [NotMapped]
    public string ListingType => IsAuction == true ? "Auction"
        : AllowBestOffer == true ? "BestOffer"
        : "BuyItNow";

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

