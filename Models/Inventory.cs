using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("Inventory")]
public class Inventory
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("productId")]
    public int? ProductId { get; set; }

    [ConcurrencyCheck]
    [Range(0, int.MaxValue, ErrorMessage = "Số lượng tồn kho không được âm")]
    [Column("quantity")]
    public int? Quantity { get; set; }

    [Column("lastUpdated", TypeName = "datetime")]
    public DateTime? LastUpdated { get; set; }

    [ForeignKey(nameof(ProductId))]
    public virtual Product? Product { get; set; }
}

