using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JanIvanProject.Api.Models.Entities;

public class DrawResult
{
    [Key]
    public int Id { get; set; }

    public DateTime DrawDateUtc { get; set; }

    public int TotalTickets { get; set; }

    [Column(TypeName = "decimal(18,8)")]
    public decimal TotalPotBtc { get; set; }

    [Column(TypeName = "decimal(18,8)")]
    public decimal OwnerCutBtc { get; set; }

    public bool IsComplete { get; set; }

    public bool PayoutsProcessed { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public ICollection<DrawWinner> Winners { get; set; } = new List<DrawWinner>();

    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();

    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
