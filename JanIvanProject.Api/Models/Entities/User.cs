using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JanIvanProject.Api.Models.Entities;

public class User
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string WalletAddress { get; set; } = string.Empty;

    public int TicketsPurchasedThisMonth { get; set; }

    public DateTime MonthResetUtc { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();

    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
