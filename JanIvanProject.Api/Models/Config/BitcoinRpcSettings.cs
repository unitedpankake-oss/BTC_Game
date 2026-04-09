namespace JanIvanProject.Api.Models.Config;

public class BitcoinRpcSettings
{
    public const string SectionName = "BitcoinRpc";

    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 8332;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public int MinConfirmations { get; set; } = 3;
}
