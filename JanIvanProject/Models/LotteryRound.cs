namespace JanIvanProject.Models
{
    public class LotteryRound
    {
        public int RoundId { get; set; }
        public DateTime StartDateUtc { get; set; }
        public DateTime EndDateUtc { get; set; }
        public int TotalTickets { get; set; }
        public decimal TicketPriceBtc { get; set; } = 0.001m;
        public decimal PrizePoolBtc => TotalTickets * TicketPriceBtc;
        public bool IsDrawing { get; set; }
        public DateTime? DrawingStartedUtc { get; set; }
        public bool IsComplete { get; set; }
        public List<WinnerRecord> Winners { get; set; } = new();
        public Dictionary<string, int> WalletTickets { get; set; } = new();
    }
}
