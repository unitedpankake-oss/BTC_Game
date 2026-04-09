namespace JanIvanProject.Models
{
    public class WinnerRecord
    {
        public string WalletAddress { get; set; } = string.Empty;
        public decimal PrizeBtc { get; set; }
        public bool IsMainWinner { get; set; }
        public int RoundId { get; set; }
        public DateTime DrawDateUtc { get; set; }
    }
}
