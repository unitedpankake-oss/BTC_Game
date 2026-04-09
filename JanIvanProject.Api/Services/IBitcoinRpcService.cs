namespace JanIvanProject.Api.Services;

public interface IBitcoinRpcService
{
    Task<TransactionInfo?> GetTransactionAsync(string txId);
    Task<bool> ValidatePaymentAsync(string txId, string expectedAddress, decimal expectedAmount);
    Task<string> SendToAddressAsync(string address, decimal amount);
}

public class TransactionInfo
{
    public string TxId { get; set; } = string.Empty;
    public int Confirmations { get; set; }
    public List<TransactionOutput> Outputs { get; set; } = new();
}

public class TransactionOutput
{
    public decimal Value { get; set; }
    public string? Address { get; set; }
}
