using JanIvanProject.Api.Models.Dto;

namespace JanIvanProject.Api.Services;

public interface ITicketService
{
    Task<BuyTicketResponse> BuyTicketAsync(BuyTicketRequest request);
    Task<UserStatusResponse?> GetUserStatusAsync(string walletAddress);
    Task<PotResponse> GetPotAsync();
}
