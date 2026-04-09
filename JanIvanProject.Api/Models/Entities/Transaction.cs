using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JanIvanProject.Api.Models.Entities;

public class Transaction
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string TxId { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string FromAddress { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string ToAddress { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,8)")]
    public decimal AmountBtc { get; set; }

    public int Confirmations { get; set; }

    public TransactionType Type { get; set; }

    public TransactionStatus Status { get; set; }

    public int? UserId { get; set; }

    [ForeignKey(nameof(UserId))]
    public User? User { get; set; }

    public int? DrawResultId { get; set; }

    [ForeignKey(nameof(DrawResultId))]
    public DrawResult? DrawResult { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public int RetryCount { get; set; }

    [MaxLength(500)]
    public string? ErrorMessage { get; set; }
}

public enum TransactionType
{
    TicketPayment,
    WinnerPayout,
    OwnerPayout
}

public enum TransactionStatus
{
    Pending,
    Confirmed,
    Failed
}
