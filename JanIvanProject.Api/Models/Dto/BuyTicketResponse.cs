namespace JanIvanProject.Api.Models.Dto;

public class BuyTicketResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TicketsBought { get; set; }
    public int TotalTicketsThisMonth { get; set; }
}
