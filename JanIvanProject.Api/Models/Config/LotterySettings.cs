namespace JanIvanProject.Api.Models.Config;

public class LotterySettings
{
    public const string SectionName = "Lottery";

    public decimal TicketPriceBtc { get; set; } = 0.001m;
    public int MaxTicketsPerWallet { get; set; } = 5;
    public string OwnerWalletAddress { get; set; } = string.Empty;
    public string DepositWalletAddress { get; set; } = string.Empty;
    public string AdminApiKey { get; set; } = string.Empty;
    public decimal OwnerCutPercent { get; set; } = 0.05m;
    public decimal MainWinnerPercent { get; set; } = 0.70m;
    public decimal AdditionalWinnersPercent { get; set; } = 0.25m;
    public int AdditionalWinnerThreshold { get; set; } = 500;
    public int PayoutMaxRetries { get; set; } = 3;
}
