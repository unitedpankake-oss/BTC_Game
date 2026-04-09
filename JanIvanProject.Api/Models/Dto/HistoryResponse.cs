namespace JanIvanProject.Api.Models.Dto;

public class HistoryResponse
{
    public List<DrawHistoryItem> Draws { get; set; } = new();
}

public class DrawHistoryItem
{
    public int DrawId { get; set; }
    public DateTime DrawDateUtc { get; set; }
    public int TotalTickets { get; set; }
    public decimal TotalPotBtc { get; set; }
    public List<WinnerItem> Winners { get; set; } = new();
}

public class WinnerItem
{
    public string WalletAddress { get; set; } = string.Empty;
    public decimal PrizeBtc { get; set; }
    public bool IsMainWinner { get; set; }
    public string? PayoutTxId { get; set; }
}
