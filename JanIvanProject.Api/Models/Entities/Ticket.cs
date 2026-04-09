using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JanIvanProject.Api.Models.Entities;

public class Ticket
{
    [Key]
    public int Id { get; set; }

    public int UserId { get; set; }

    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;

    [Required]
    [MaxLength(100)]
    public string WalletAddress { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string PaymentTxId { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,8)")]
    public decimal AmountBtc { get; set; }

    public int? DrawResultId { get; set; }

    [ForeignKey(nameof(DrawResultId))]
    public DrawResult? DrawResult { get; set; }

    public DateTime PurchasedUtc { get; set; } = DateTime.UtcNow;

    public bool IsVerified { get; set; }
}
