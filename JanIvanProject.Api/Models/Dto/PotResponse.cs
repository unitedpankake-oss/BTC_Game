namespace JanIvanProject.Api.Models.Dto;

public class PotResponse
{
    public decimal TotalPotBtc { get; set; }
    public int TotalTickets { get; set; }
    public decimal TicketPriceBtc { get; set; }
    public DateTime DrawDateUtc { get; set; }
}
