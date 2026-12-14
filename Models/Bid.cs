using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("Bid")]
public class Bid
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("productId")]
    public int? ProductId { get; set; }

    [Column("bidderId")]
    public int? BidderId { get; set; }

    [Column("amount", TypeName = "decimal(10, 2)")]
    public decimal? Amount { get; set; }

    [Column("bidTime", TypeName = "datetime")]
    public DateTime? BidTime { get; set; }

    /// <summary>
    /// Giá tối đa người mua sẵn sàng trả — hệ thống tự động đặt lệnh Proxy Bidding đến mức này
    /// </summary>
    [Column("maxAmount", TypeName = "decimal(10,2)")]
    public decimal? MaxAmount { get; set; }

    [ForeignKey(nameof(ProductId))]
    public virtual Product? Product { get; set; }

    [ForeignKey(nameof(BidderId))]
    public virtual User? Bidder { get; set; }
}

