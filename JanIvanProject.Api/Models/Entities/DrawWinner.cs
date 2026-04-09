using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JanIvanProject.Api.Models.Entities;

public class DrawWinner
{
    [Key]
    public int Id { get; set; }

    public int DrawResultId { get; set; }

    [ForeignKey(nameof(DrawResultId))]
    public DrawResult DrawResult { get; set; } = null!;

    [Required]
    [MaxLength(100)]
    public string WalletAddress { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,8)")]
    public decimal PrizeBtc { get; set; }

    public bool IsMainWinner { get; set; }

    [MaxLength(100)]
    public string? PayoutTxId { get; set; }

    public bool PayoutComplete { get; set; }
}
