using JanIvanProject.Models;

namespace JanIvanProject.Services
{
    public class LotteryService : ILotteryService
    {
        private readonly object _lock = new();
        private LotteryRound _currentRound;
        private readonly List<LotteryRound> _completedRounds = new();
        private readonly Dictionary<string, decimal> _walletBalances = new();
        private static readonly Random _random = new();
        private int _nextRoundId = 1;

        private const decimal TicketPrice = 0.001m;
        private const int MaxTicketsPerWallet = 5;
        private const int DrawDelaySeconds = 5;

        public event Action? OnStateChanged;

        public LotteryService()
        {
            _currentRound = CreateNewRound();
        }

        private LotteryRound CreateNewRound()
        {
            var now = DateTime.UtcNow;
            var endOfMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1);
            return new LotteryRound
            {
                RoundId = _nextRoundId++,
                StartDateUtc = now,
                EndDateUtc = endOfMonth,
                TicketPriceBtc = TicketPrice
            };
        }

        public LotteryRound GetCurrentRound()
        {
            lock (_lock)
            {
                return _currentRound;
            }
        }

        public List<LotteryRound> GetCompletedRounds()
        {
            lock (_lock)
            {
                return _completedRounds.ToList();
            }
        }

        public TicketPurchaseResult PurchaseTickets(string walletAddress, int count)
        {
            lock (_lock)
            {
                if (string.IsNullOrWhiteSpace(walletAddress))
                    return new TicketPurchaseResult { Success = false, Message = "Invalid wallet address." };

                if (_currentRound.IsComplete || _currentRound.IsDrawing)
                    return new TicketPurchaseResult { Success = false, Message = "Round is closed. Please wait for the next round." };

                if (count < 1 || count > MaxTicketsPerWallet)
                    return new TicketPurchaseResult { Success = false, Message = $"You can only buy 1–{MaxTicketsPerWallet} tickets at a time." };

                var currentTickets = _currentRound.WalletTickets.GetValueOrDefault(walletAddress, 0);
                if (currentTickets + count > MaxTicketsPerWallet)
                    return new TicketPurchaseResult
                    {
                        Success = false,
                        Message = $"Limit exceeded. You already have {currentTickets} ticket(s) this month. Maximum is {MaxTicketsPerWallet}.",
                        TotalTicketsThisMonth = currentTickets
                    };

                var cost = count * _currentRound.TicketPriceBtc;
                var balance = GetWalletBalanceInternal(walletAddress);
                if (balance < cost)
                    return new TicketPurchaseResult { Success = false, Message = $"Insufficient balance. Need {cost:F4} BTC, have {balance:F4} BTC." };

                _walletBalances[walletAddress] = balance - cost;
                _currentRound.WalletTickets[walletAddress] = currentTickets + count;
                _currentRound.TotalTickets += count;

                var result = new TicketPurchaseResult
                {
                    Success = true,
                    Message = $"Successfully purchased {count} ticket(s)!",
                    TicketsBought = count,
                    TotalTicketsThisMonth = currentTickets + count
                };

                OnStateChanged?.Invoke();
                return result;
            }
        }

        public int GetWalletTicketsThisRound(string walletAddress)
        {
            lock (_lock)
            {
                return _currentRound.WalletTickets.GetValueOrDefault(walletAddress, 0);
            }
        }

        public decimal GetWalletBalance(string walletAddress)
        {
            lock (_lock)
            {
                return GetWalletBalanceInternal(walletAddress);
            }
        }

        private decimal GetWalletBalanceInternal(string walletAddress)
        {
            if (!_walletBalances.ContainsKey(walletAddress))
                _walletBalances[walletAddress] = 0.05m;
            return _walletBalances[walletAddress];
        }

        public void CheckAndAdvanceRound()
        {
            lock (_lock)
            {
                if (_currentRound.IsComplete)
                    return;

                if (DateTime.UtcNow < _currentRound.EndDateUtc)
                    return;

                if (!_currentRound.IsDrawing)
                {
                    _currentRound.IsDrawing = true;
                    _currentRound.DrawingStartedUtc = DateTime.UtcNow;
                    OnStateChanged?.Invoke();
                    return;
                }

                if (_currentRound.DrawingStartedUtc.HasValue &&
                    (DateTime.UtcNow - _currentRound.DrawingStartedUtc.Value).TotalSeconds >= DrawDelaySeconds)
                {
                    DrawWinners();
                    _currentRound.IsDrawing = false;
                    _currentRound.IsComplete = true;
                    _completedRounds.Insert(0, _currentRound);
                    _currentRound = CreateNewRound();
                    OnStateChanged?.Invoke();
                }
            }
        }

        private void DrawWinners()
        {
            var round = _currentRound;
            if (round.TotalTickets == 0)
                return;

            var pool = round.PrizePoolBtc;
            var ownerCut = pool * 0.05m;
            var participantPool = pool - ownerCut;

            var ticketPool = new List<string>();
            foreach (var kvp in round.WalletTickets)
            {
                for (int i = 0; i < kvp.Value; i++)
                    ticketPool.Add(kvp.Key);
            }

            if (round.TotalTickets < 500)
            {
                var winnerIdx = _random.Next(ticketPool.Count);
                round.Winners.Add(new WinnerRecord
                {
                    WalletAddress = ticketPool[winnerIdx],
                    PrizeBtc = participantPool,
                    IsMainWinner = true,
                    RoundId = round.RoundId,
                    DrawDateUtc = DateTime.UtcNow
                });
            }
            else
            {
                var mainPrize = pool * 0.70m;
                var additionalPool = pool * 0.25m;
                var additionalWinnerCount = Math.Max(1, round.TotalTickets / 500);

                var mainWinnerIdx = _random.Next(ticketPool.Count);
                var mainWinner = ticketPool[mainWinnerIdx];
                round.Winners.Add(new WinnerRecord
                {
                    WalletAddress = mainWinner,
                    PrizeBtc = mainPrize,
                    IsMainWinner = true,
                    RoundId = round.RoundId,
                    DrawDateUtc = DateTime.UtcNow
                });

                var prizePerAdditional = additionalPool / additionalWinnerCount;
                var usedWallets = new HashSet<string> { mainWinner };

                for (int i = 0; i < additionalWinnerCount; i++)
                {
                    var availableTickets = ticketPool.Where(w => !usedWallets.Contains(w)).ToList();
                    if (availableTickets.Count == 0)
                        availableTickets = ticketPool;

                    var idx = _random.Next(availableTickets.Count);
                    var winner = availableTickets[idx];
                    usedWallets.Add(winner);

                    round.Winners.Add(new WinnerRecord
                    {
                        WalletAddress = winner,
                        PrizeBtc = prizePerAdditional,
                        IsMainWinner = false,
                        RoundId = round.RoundId,
                        DrawDateUtc = DateTime.UtcNow
                    });
                }
            }

            foreach (var winner in round.Winners)
            {
                if (!_walletBalances.ContainsKey(winner.WalletAddress))
                    _walletBalances[winner.WalletAddress] = 0m;
                _walletBalances[winner.WalletAddress] += winner.PrizeBtc;
            }
        }
    }
}
