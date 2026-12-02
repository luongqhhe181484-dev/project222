using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SellerPlatform.Models;

[Table("Message")]
public class Message
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("senderId")]
    public int? SenderId { get; set; }

    [Column("receiverId")]
    public int? ReceiverId { get; set; }

    [Column("content")]
    public string? Content { get; set; }

    [Column("timestamp", TypeName = "datetime")]
    public DateTime? Timestamp { get; set; }

    [ForeignKey(nameof(SenderId))]
    public virtual User? Sender { get; set; }

    [ForeignKey(nameof(ReceiverId))]
    public virtual User? Receiver { get; set; }
}

