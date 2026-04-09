namespace JanIvanProject.Api.Models.Dto;

public class UserStatusResponse
{
    public string WalletAddress { get; set; } = string.Empty;
    public int TicketsPurchasedThisMonth { get; set; }
    public int RemainingTickets { get; set; }
    public DateTime MemberSince { get; set; }
}
