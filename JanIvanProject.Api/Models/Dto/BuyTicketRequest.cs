using System.ComponentModel.DataAnnotations;

namespace JanIvanProject.Api.Models.Dto;

public class BuyTicketRequest
{
    [Required]
    [MaxLength(100)]
    public string WalletAddress { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string TransactionId { get; set; } = string.Empty;

    [Range(1, 5)]
    public int Count { get; set; } = 1;
}
