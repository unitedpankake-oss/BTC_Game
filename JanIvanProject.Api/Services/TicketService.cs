using JanIvanProject.Api.Data;
using JanIvanProject.Api.Models.Config;
using JanIvanProject.Api.Models.Dto;
using JanIvanProject.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace JanIvanProject.Api.Services;

public class TicketService : ITicketService
{
    private readonly LotteryDbContext _db;
    private readonly IBitcoinRpcService _rpc;
    private readonly LotterySettings _settings;
    private readonly ILogger<TicketService> _logger;

    public TicketService(
        LotteryDbContext db,
        IBitcoinRpcService rpc,
        IOptions<LotterySettings> settings,
        ILogger<TicketService> logger)
    {
        _db = db;
        _rpc = rpc;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<BuyTicketResponse> BuyTicketAsync(BuyTicketRequest request)
    {
        // Prevent double-spending: check if this transaction was already used
        var txAlreadyUsed = await _db.Tickets.AnyAsync(t => t.PaymentTxId == request.TransactionId);
        if (txAlreadyUsed)
        {
            return new BuyTicketResponse
            {
                Success = false,
                Message = "This transaction has already been used to purchase tickets."
            };
        }

        // Get or create user
        var user = await _db.Users.FirstOrDefaultAsync(u => u.WalletAddress == request.WalletAddress);
        if (user == null)
        {
            user = new User
            {
                WalletAddress = request.WalletAddress,
                MonthResetUtc = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc),
                CreatedUtc = DateTime.UtcNow
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync();
        }

        // Lazy monthly reset
        EnsureMonthlyReset(user);

        // Check monthly limit
        if (user.TicketsPurchasedThisMonth + request.Count > _settings.MaxTicketsPerWallet)
        {
            var remaining = _settings.MaxTicketsPerWallet - user.TicketsPurchasedThisMonth;
            return new BuyTicketResponse
            {
                Success = false,
                Message = $"Monthly limit exceeded. You can buy {remaining} more ticket(s) this month.",
                TotalTicketsThisMonth = user.TicketsPurchasedThisMonth
            };
        }

        // Verify BTC payment via Bitcoin node RPC
        var expectedAmount = _settings.TicketPriceBtc * request.Count;
        var depositAddress = !string.IsNullOrEmpty(_settings.DepositWalletAddress)
            ? _settings.DepositWalletAddress
            : _settings.OwnerWalletAddress;

        var isValid = await _rpc.ValidatePaymentAsync(
            request.TransactionId, depositAddress, expectedAmount);

        if (!isValid)
        {
            return new BuyTicketResponse
            {
                Success = false,
                Message = "Payment verification failed. Ensure the transaction ID is correct, " +
                          "the payment was sent to the correct address with the right amount, " +
                          "and has enough confirmations."
            };
        }

        // Create tickets
        var now = DateTime.UtcNow;
        for (int i = 0; i < request.Count; i++)
        {
            _db.Tickets.Add(new Ticket
            {
                UserId = user.Id,
                WalletAddress = request.WalletAddress,
                PaymentTxId = request.TransactionId,
                AmountBtc = _settings.TicketPriceBtc,
                PurchasedUtc = now,
                IsVerified = true
            });
        }

        // Record the incoming transaction
        _db.Transactions.Add(new Transaction
        {
            TxId = request.TransactionId,
            FromAddress = request.WalletAddress,
            ToAddress = depositAddress,
            AmountBtc = expectedAmount,
            Confirmations = 0,
            Type = TransactionType.TicketPayment,
            Status = TransactionStatus.Confirmed,
            UserId = user.Id,
            CreatedUtc = now
        });

        user.TicketsPurchasedThisMonth += request.Count;
        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "User {Wallet} purchased {Count} ticket(s) via tx {TxId}",
            request.WalletAddress, request.Count, request.TransactionId);

        return new BuyTicketResponse
        {
            Success = true,
            Message = $"Successfully purchased {request.Count} ticket(s)!",
            TicketsBought = request.Count,
            TotalTicketsThisMonth = user.TicketsPurchasedThisMonth
        };
    }

    public async Task<UserStatusResponse?> GetUserStatusAsync(string walletAddress)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.WalletAddress == walletAddress);
        if (user == null) return null;

        EnsureMonthlyReset(user);
        await _db.SaveChangesAsync();

        return new UserStatusResponse
        {
            WalletAddress = user.WalletAddress,
            TicketsPurchasedThisMonth = user.TicketsPurchasedThisMonth,
            RemainingTickets = _settings.MaxTicketsPerWallet - user.TicketsPurchasedThisMonth,
            MemberSince = user.CreatedUtc
        };
    }

    public async Task<PotResponse> GetPotAsync()
    {
        var undrawnTickets = await _db.Tickets
            .Where(t => t.DrawResultId == null && t.IsVerified)
            .ToListAsync();

        var totalPot = undrawnTickets.Sum(t => t.AmountBtc);
        var totalTickets = undrawnTickets.Count;

        // Next draw date: last day of current month at 23:55 UTC
        var now = DateTime.UtcNow;
        var lastDay = DateTime.DaysInMonth(now.Year, now.Month);
        var drawDate = new DateTime(now.Year, now.Month, lastDay, 23, 55, 0, DateTimeKind.Utc);
        if (drawDate < now)
        {
            var nextMonth = now.AddMonths(1);
            var nextLastDay = DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month);
            drawDate = new DateTime(nextMonth.Year, nextMonth.Month, nextLastDay, 23, 55, 0, DateTimeKind.Utc);
        }

        return new PotResponse
        {
            TotalPotBtc = totalPot,
            TotalTickets = totalTickets,
            TicketPriceBtc = _settings.TicketPriceBtc,
            DrawDateUtc = drawDate
        };
    }

    private void EnsureMonthlyReset(User user)
    {
        var now = DateTime.UtcNow;
        if (user.MonthResetUtc.Year != now.Year || user.MonthResetUtc.Month != now.Month)
        {
            user.TicketsPurchasedThisMonth = 0;
            user.MonthResetUtc = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        }
    }
}
