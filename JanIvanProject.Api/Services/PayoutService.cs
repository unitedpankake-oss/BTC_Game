using JanIvanProject.Api.Data;
using JanIvanProject.Api.Models.Config;
using JanIvanProject.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace JanIvanProject.Api.Services;

public class PayoutService : IPayoutService
{
    private readonly LotteryDbContext _db;
    private readonly IBitcoinRpcService _rpc;
    private readonly LotterySettings _settings;
    private readonly ILogger<PayoutService> _logger;

    public PayoutService(
        LotteryDbContext db,
        IBitcoinRpcService rpc,
        IOptions<LotterySettings> settings,
        ILogger<PayoutService> logger)
    {
        _db = db;
        _rpc = rpc;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task ProcessPayoutsAsync(int drawResultId)
    {
        var draw = await _db.DrawResults
            .Include(d => d.Winners)
            .FirstOrDefaultAsync(d => d.Id == drawResultId);

        if (draw == null || draw.PayoutsProcessed)
            return;

        var depositAddress = !string.IsNullOrEmpty(_settings.DepositWalletAddress)
            ? _settings.DepositWalletAddress
            : _settings.OwnerWalletAddress;

        // Process winner payouts
        foreach (var winner in draw.Winners.Where(w => !w.PayoutComplete))
        {
            await ProcessSinglePayoutAsync(draw, winner, depositAddress);
        }

        // Process owner payout
        if (draw.OwnerCutBtc > 0 && !string.IsNullOrEmpty(_settings.OwnerWalletAddress))
        {
            await ProcessOwnerPayoutAsync(draw, depositAddress);
        }

        // Mark draw as fully paid out if all winners are complete
        if (draw.Winners.All(w => w.PayoutComplete))
        {
            draw.PayoutsProcessed = true;
            await _db.SaveChangesAsync();
            _logger.LogInformation("All payouts for draw {DrawId} completed", drawResultId);
        }
    }

    private async Task ProcessSinglePayoutAsync(
        DrawResult draw, DrawWinner winner, string fromAddress)
    {
        for (int attempt = 0; attempt <= _settings.PayoutMaxRetries; attempt++)
        {
            try
            {
                var txId = await _rpc.SendToAddressAsync(winner.WalletAddress, winner.PrizeBtc);

                winner.PayoutTxId = txId;
                winner.PayoutComplete = true;

                _db.Transactions.Add(new Transaction
                {
                    TxId = txId,
                    FromAddress = fromAddress,
                    ToAddress = winner.WalletAddress,
                    AmountBtc = winner.PrizeBtc,
                    Type = TransactionType.WinnerPayout,
                    Status = TransactionStatus.Confirmed,
                    DrawResultId = draw.Id,
                    CreatedUtc = DateTime.UtcNow
                });

                await _db.SaveChangesAsync();

                _logger.LogInformation(
                    "Payout of {Amount} BTC to {Address} successful. TxId: {TxId}",
                    winner.PrizeBtc, winner.WalletAddress, txId);
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Payout attempt {Attempt}/{Max} failed for {Address}",
                    attempt + 1, _settings.PayoutMaxRetries + 1, winner.WalletAddress);

                if (attempt == _settings.PayoutMaxRetries)
                {
                    _db.Transactions.Add(new Transaction
                    {
                        TxId = string.Empty,
                        FromAddress = fromAddress,
                        ToAddress = winner.WalletAddress,
                        AmountBtc = winner.PrizeBtc,
                        Type = TransactionType.WinnerPayout,
                        Status = TransactionStatus.Failed,
                        DrawResultId = draw.Id,
                        RetryCount = attempt + 1,
                        ErrorMessage = ex.Message.Length > 500
                            ? ex.Message[..500]
                            : ex.Message,
                        CreatedUtc = DateTime.UtcNow
                    });
                    await _db.SaveChangesAsync();

                    _logger.LogError(
                        "Payout to {Address} failed after {Attempts} attempts",
                        winner.WalletAddress, attempt + 1);
                }

                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)));
            }
        }
    }

    private async Task ProcessOwnerPayoutAsync(DrawResult draw, string fromAddress)
    {
        // Check if owner payout already exists for this draw
        var ownerPayoutExists = await _db.Transactions
            .AnyAsync(t => t.DrawResultId == draw.Id && t.Type == TransactionType.OwnerPayout);

        if (ownerPayoutExists) return;

        for (int attempt = 0; attempt <= _settings.PayoutMaxRetries; attempt++)
        {
            try
            {
                var txId = await _rpc.SendToAddressAsync(
                    _settings.OwnerWalletAddress, draw.OwnerCutBtc);

                _db.Transactions.Add(new Transaction
                {
                    TxId = txId,
                    FromAddress = fromAddress,
                    ToAddress = _settings.OwnerWalletAddress,
                    AmountBtc = draw.OwnerCutBtc,
                    Type = TransactionType.OwnerPayout,
                    Status = TransactionStatus.Confirmed,
                    DrawResultId = draw.Id,
                    CreatedUtc = DateTime.UtcNow
                });
                await _db.SaveChangesAsync();

                _logger.LogInformation(
                    "Owner payout of {Amount} BTC successful. TxId: {TxId}",
                    draw.OwnerCutBtc, txId);
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Owner payout attempt {Attempt}/{Max} failed",
                    attempt + 1, _settings.PayoutMaxRetries + 1);

                if (attempt == _settings.PayoutMaxRetries)
                {
                    _db.Transactions.Add(new Transaction
                    {
                        TxId = string.Empty,
                        FromAddress = fromAddress,
                        ToAddress = _settings.OwnerWalletAddress,
                        AmountBtc = draw.OwnerCutBtc,
                        Type = TransactionType.OwnerPayout,
                        Status = TransactionStatus.Failed,
                        DrawResultId = draw.Id,
                        RetryCount = attempt + 1,
                        ErrorMessage = ex.Message.Length > 500
                            ? ex.Message[..500]
                            : ex.Message,
                        CreatedUtc = DateTime.UtcNow
                    });
                    await _db.SaveChangesAsync();
                }

                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)));
            }
        }
    }
}
