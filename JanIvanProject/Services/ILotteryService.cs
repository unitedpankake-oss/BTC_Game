using JanIvanProject.Models;

namespace JanIvanProject.Services
{
    public interface ILotteryService
    {
        event Action? OnStateChanged;
        LotteryRound GetCurrentRound();
        List<LotteryRound> GetCompletedRounds();
        TicketPurchaseResult PurchaseTickets(string walletAddress, int count);
        int GetWalletTicketsThisRound(string walletAddress);
        decimal GetWalletBalance(string walletAddress);
        void CheckAndAdvanceRound();
    }
}
