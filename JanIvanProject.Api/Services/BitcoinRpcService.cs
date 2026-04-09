using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using JanIvanProject.Api.Models.Config;
using Microsoft.Extensions.Options;

namespace JanIvanProject.Api.Services;

public class BitcoinRpcService : IBitcoinRpcService
{
    private readonly HttpClient _httpClient;
    private readonly BitcoinRpcSettings _settings;
    private readonly ILogger<BitcoinRpcService> _logger;

    public BitcoinRpcService(
        HttpClient httpClient,
        IOptions<BitcoinRpcSettings> settings,
        ILogger<BitcoinRpcService> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;

        var credentials = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{_settings.Username}:{_settings.Password}"));
        _httpClient.BaseAddress = new Uri($"http://{_settings.Host}:{_settings.Port}");
        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Basic", credentials);
    }

    public async Task<TransactionInfo?> GetTransactionAsync(string txId)
    {
        try
        {
            var result = await CallRpcAsync("getrawtransaction", txId, true);
            if (result == null) return null;

            var info = new TransactionInfo
            {
                TxId = result.Value.GetProperty("txid").GetString() ?? txId,
                Confirmations = result.Value.TryGetProperty("confirmations", out var conf)
                    ? conf.GetInt32() : 0
            };

            if (result.Value.TryGetProperty("vout", out var vouts))
            {
                foreach (var vout in vouts.EnumerateArray())
                {
                    var output = new TransactionOutput
                    {
                        Value = vout.GetProperty("value").GetDecimal()
                    };

                    if (vout.TryGetProperty("scriptPubKey", out var spk))
                    {
                        if (spk.TryGetProperty("address", out var addr))
                        {
                            output.Address = addr.GetString();
                        }
                        else if (spk.TryGetProperty("addresses", out var addrs))
                        {
                            var first = addrs.EnumerateArray().FirstOrDefault();
                            if (first.ValueKind == JsonValueKind.String)
                                output.Address = first.GetString();
                        }
                    }

                    info.Outputs.Add(output);
                }
            }

            return info;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get transaction {TxId}", txId);
            return null;
        }
    }

    public async Task<bool> ValidatePaymentAsync(
        string txId, string expectedAddress, decimal expectedAmount)
    {
        var tx = await GetTransactionAsync(txId);
        if (tx == null) return false;

        if (tx.Confirmations < _settings.MinConfirmations)
            return false;

        var matchingOutput = tx.Outputs.FirstOrDefault(o =>
            string.Equals(o.Address, expectedAddress, StringComparison.OrdinalIgnoreCase)
            && o.Value >= expectedAmount);

        return matchingOutput != null;
    }

    public async Task<string> SendToAddressAsync(string address, decimal amount)
    {
        var result = await CallRpcAsync("sendtoaddress", address, amount);
        return result?.GetString()
            ?? throw new InvalidOperationException("No transaction ID returned from sendtoaddress");
    }

    private async Task<JsonElement?> CallRpcAsync(string method, params object[] parameters)
    {
        var request = new
        {
            jsonrpc = "1.0",
            id = Guid.NewGuid().ToString(),
            method,
            @params = parameters
        };

        var json = JsonSerializer.Serialize(request);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync("/", content);
        response.EnsureSuccessStatusCode();

        using var doc = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());

        var root = doc.RootElement;

        if (root.TryGetProperty("error", out var error)
            && error.ValueKind != JsonValueKind.Null)
        {
            var msg = error.TryGetProperty("message", out var m) ? m.GetString() : "Unknown RPC error";
            throw new InvalidOperationException($"Bitcoin RPC error: {msg}");
        }

        if (root.TryGetProperty("result", out var resultElement))
        {
            return resultElement.Clone();
        }

        return null;
    }
}
