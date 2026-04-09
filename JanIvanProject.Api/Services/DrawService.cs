using System.Security.Cryptography;
using JanIvanProject.Api.Data;
using JanIvanProject.Api.Models.Config;
using JanIvanProject.Api.Models.Dto;
using JanIvanProject.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace JanIvanProject.Api.Services;

public class DrawService : IDrawService
{
    private readonly LotteryDbContext _db;
    private readonly LotterySettings _settings;
    private readonly ILogger<DrawService> _logger;

    public DrawService(
        LotteryDbContext db,
        IOptions<LotterySettings> settings,
        ILogger<DrawService> logger)
    {
        _db = db;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<DrawResponse> ExecuteDrawAsync()
    {
        // Get all un-drawn verified tickets
        var tickets = await _db.Tickets
            .Where(t => t.DrawResultId == null && t.IsVerified)
            .Include(t => t.User)
            .ToListAsync();

        if (!tickets.Any())
        {
            return new DrawResponse
            {
                Success = false,
                Message = "No tickets available for the draw."
            };
        }

        var totalPot = tickets.Sum(t => t.AmountBtc);
        var ownerCut = totalPot * _settings.OwnerCutPercent;

        // Create draw result
        var drawResult = new DrawResult
        {
            DrawDateUtc = DateTime.UtcNow,
            TotalTickets = tickets.Count,
            TotalPotBtc = totalPot,
            OwnerCutBtc = ownerCut,
            CreatedUtc = DateTime.UtcNow
        };
        _db.DrawResults.Add(drawResult);
        await _db.SaveChangesAsync();

        // Lock entries: assign all tickets to this draw
        foreach (var ticket in tickets)
        {
            ticket.DrawResultId = drawResult.Id;
        }
        await _db.SaveChangesAsync();

        // Select winners using cryptographically secure RNG
        var winners = SelectWinners(tickets, drawResult, totalPot, ownerCut);

        _db.DrawWinners.AddRange(winners);
        drawResult.IsComplete = true;
        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "Draw {DrawId} completed: {TotalTickets} tickets, {TotalPot} BTC pot, {WinnerCount} winner(s)",
            drawResult.Id, tickets.Count, totalPot, winners.Count);

        return new DrawResponse
        {
            Success = true,
            Message = $"Draw completed. {winners.Count} winner(s) selected from {tickets.Count} tickets.",
            DrawId = drawResult.Id,
            Winners = winners.Select(w => new WinnerItem
            {
                WalletAddress = w.WalletAddress,
                PrizeBtc = w.PrizeBtc,
                IsMainWinner = w.IsMainWinner
            }).ToList()
        };
    }

    public async Task<HistoryResponse> GetHistoryAsync()
    {
        var draws = await _db.DrawResults
            .Include(d => d.Winners)
            .Where(d => d.IsComplete)
            .OrderByDescending(d => d.DrawDateUtc)
            .Take(50)
            .ToListAsync();

        return new HistoryResponse
        {
            Draws = draws.Select(d => new DrawHistoryItem
            {
                DrawId = d.Id,
                DrawDateUtc = d.DrawDateUtc,
                TotalTickets = d.TotalTickets,
                TotalPotBtc = d.TotalPotBtc,
                Winners = d.Winners.Select(w => new WinnerItem
                {
                    WalletAddress = w.WalletAddress,
                    PrizeBtc = w.PrizeBtc,
                    IsMainWinner = w.IsMainWinner,
                    PayoutTxId = w.PayoutTxId
                }).ToList()
            }).ToList()
        };
    }

    private List<DrawWinner> SelectWinners(
        List<Ticket> tickets, DrawResult drawResult, decimal totalPot, decimal ownerCut)
    {
        var winners = new List<DrawWinner>();

        if (tickets.Count < _settings.AdditionalWinnerThreshold)
        {
            // < 500 tickets: 1 winner gets 95% (totalPot - ownerCut)
            var prizePool = totalPot - ownerCut;
            var mainWinnerTicket = SelectRandomTicket(tickets);

            winners.Add(new DrawWinner
            {
                DrawResultId = drawResult.Id,
                WalletAddress = mainWinnerTicket.WalletAddress,
                PrizeBtc = prizePool,
                IsMainWinner = true
            });
        }
        else
        {
            // >= 500 tickets: main winner 70%, additional winners share 25%, owner 5%
            var mainPrize = totalPot * _settings.MainWinnerPercent;
            var additionalPool = totalPot * _settings.AdditionalWinnersPercent;
            var additionalWinnerCount = tickets.Count / _settings.AdditionalWinnerThreshold;

            // Select main winner
            var mainWinnerTicket = SelectRandomTicket(tickets);
            winners.Add(new DrawWinner
            {
                DrawResultId = drawResult.Id,
                WalletAddress = mainWinnerTicket.WalletAddress,
                PrizeBtc = mainPrize,
                IsMainWinner = true
            });

            // Select additional winners (unique wallets, different from main winner)
            var eligibleTickets = tickets
                .Where(t => t.WalletAddress != mainWinnerTicket.WalletAddress)
                .ToList();

            var selectedWallets = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                mainWinnerTicket.WalletAddress
            };

            var actualAdditionalCount = 0;
            var perWinnerPrize = additionalWinnerCount > 0
                ? additionalPool / additionalWinnerCount
                : 0;

            while (actualAdditionalCount < additionalWinnerCount && eligibleTickets.Any())
            {
                var ticket = SelectRandomTicket(eligibleTickets);
                eligibleTickets.Remove(ticket);

                if (selectedWallets.Contains(ticket.WalletAddress))
                    continue;

                selectedWallets.Add(ticket.WalletAddress);
                winners.Add(new DrawWinner
                {
                    DrawResultId = drawResult.Id,
                    WalletAddress = ticket.WalletAddress,
                    PrizeBtc = perWinnerPrize,
                    IsMainWinner = false
                });

                actualAdditionalCount++;
            }

            // If fewer additional winners than expected, redistribute unclaimed portion
            if (actualAdditionalCount < additionalWinnerCount && actualAdditionalCount > 0)
            {
                var redistributed = additionalPool / actualAdditionalCount;
                foreach (var w in winners.Where(w => !w.IsMainWinner))
                {
                    w.PrizeBtc = redistributed;
                }
            }
        }

        return winners;
    }

    private static Ticket SelectRandomTicket(List<Ticket> tickets)
    {
        var index = RandomNumberGenerator.GetInt32(tickets.Count);
        return tickets[index];
    }
}
