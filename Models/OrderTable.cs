using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("OrderTable")]
public class OrderTable
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("buyerId")]
    public int? BuyerId { get; set; }

    [Column("addressId")]
    public int? AddressId { get; set; }

    [Column("orderDate", TypeName = "datetime")]
    public DateTime? OrderDate { get; set; }

    [Column("totalPrice", TypeName = "decimal(10, 2)")]
    public decimal? TotalPrice { get; set; }

    /// <summary>
    /// Trạng thái đơn: "Pending", "Confirmed", "Shipping", "Delivered" (Thành công), "Failed" (Thất bại)
    /// </summary>
    [StringLength(20)]
    [Column("status")]
    public string? Status { get; set; }

    [ForeignKey(nameof(BuyerId))]
    public virtual User? Buyer { get; set; }

    [ForeignKey(nameof(AddressId))]
    public virtual Address? Address { get; set; }

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public virtual ICollection<ShippingInfo> ShippingInfos { get; set; } = new List<ShippingInfo>();
    public virtual ICollection<Dispute> Disputes { get; set; } = new List<Dispute>();
    public virtual ICollection<ReturnRequest> ReturnRequests { get; set; } = new List<ReturnRequest>();
}

