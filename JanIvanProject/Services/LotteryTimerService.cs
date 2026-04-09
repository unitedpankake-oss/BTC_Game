namespace JanIvanProject.Services
{
    public class LotteryTimerService : BackgroundService
    {
        private readonly ILotteryService _lotteryService;

        public LotteryTimerService(ILotteryService lotteryService)
        {
            _lotteryService = lotteryService;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    _lotteryService.CheckAndAdvanceRound();
                }
                catch
                {
                    // Prevent background service from crashing
                }

                await Task.Delay(1000, stoppingToken);
            }
        }
    }
}
