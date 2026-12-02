using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("User")]
public class User
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [StringLength(100)]
    [Column("username")]
    public string? Username { get; set; }

    [StringLength(100)]
    [Column("email")]
    public string? Email { get; set; }

    [StringLength(255)]
    [Column("password")]
    public string? Password { get; set; }

    /// <summary>
    /// Vai trò: "Buyer", "Seller" (chưa xác minh), "VerifiedSeller" (đã xác minh - được phép đăng SP), "Admin"
    /// </summary>
    [StringLength(20)]
    [Column("role")]
    public string? Role { get; set; }

    [Column("avatarURL")]
    public string? AvatarUrl { get; set; }

    // Navigation properties
    public virtual ICollection<Address> Addresses { get; set; } = new List<Address>();
    public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    public virtual ICollection<Store> Stores { get; set; } = new List<Store>();
    public virtual ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();
}

