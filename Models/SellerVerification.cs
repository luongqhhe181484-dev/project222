using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("SellerVerification")]
public class SellerVerification
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("userId")]
    public int UserId { get; set; }

    [Required]
    [StringLength(100)]
    [Column("fullNameOnId")]
    public string FullNameOnId { get; set; } = string.Empty;

    [Required]
    [StringLength(12)]
    [Column("nationalIdNumber")]
    public string NationalIdNumber { get; set; } = string.Empty;

    [Column("dateOfBirth", TypeName = "date")]
    public DateTime DateOfBirth { get; set; }

    [Column("idExpiryDate", TypeName = "date")]
    public DateTime IdExpiryDate { get; set; }

    [Required]
    [StringLength(255)]
    [Column("idFrontImageUrl")]
    public string IdFrontImageUrl { get; set; } = string.Empty;

    [Required]
    [StringLength(255)]
    [Column("idBackImageUrl")]
    public string IdBackImageUrl { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Column("bankAccountHolderName")]
    public string BankAccountHolderName { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    [Column("bankAccountNumber")]
    public string BankAccountNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(11)]
    [Column("bankSwiftCode")]
    public string BankSwiftCode { get; set; } = string.Empty;

    [Column("verifiedAt", TypeName = "datetime")]
    public DateTime VerifiedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(UserId))]
    public virtual User? User { get; set; }
}
