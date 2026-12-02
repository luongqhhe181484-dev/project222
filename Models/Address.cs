using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("Address")]
public class Address
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("userId")]
    public int? UserId { get; set; }

    [StringLength(100)]
    [Column("fullName")]
    public string? FullName { get; set; }

    [StringLength(20)]
    [Column("phone")]
    public string? Phone { get; set; }

    [StringLength(100)]
    [Column("street")]
    public string? Street { get; set; }

    [StringLength(50)]
    [Column("city")]
    public string? City { get; set; }

    [StringLength(50)]
    [Column("state")]
    public string? State { get; set; }

    [StringLength(50)]
    [Column("country")]
    public string? Country { get; set; }

    [Column("isDefault")]
    public bool? IsDefault { get; set; }

    [ForeignKey(nameof(UserId))]
    public virtual User? User { get; set; }
}

