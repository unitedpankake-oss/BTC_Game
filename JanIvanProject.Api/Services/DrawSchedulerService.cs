namespace JanIvanProject.Api.Services;

public class DrawSchedulerService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<DrawSchedulerService> _logger;

    public DrawSchedulerService(
        IServiceProvider services,
        ILogger<DrawSchedulerService> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Draw scheduler service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var now = DateTime.UtcNow;
                var lastDayOfMonth = DateTime.DaysInMonth(now.Year, now.Month);

                // Execute draw on the last day of the month at 23:55 UTC
                if (now.Day == lastDayOfMonth && now.Hour == 23 && now.Minute >= 55)
                {
                    _logger.LogInformation("Executing automatic monthly draw");

                    using var scope = _services.CreateScope();
                    var drawService = scope.ServiceProvider.GetRequiredService<IDrawService>();
                    var result = await drawService.ExecuteDrawAsync();

                    if (result.Success && result.DrawId.HasValue)
                    {
                        _logger.LogInformation(
                            "Automatic draw {DrawId} completed. Processing payouts...",
                            result.DrawId);

                        var payoutService = scope.ServiceProvider.GetRequiredService<IPayoutService>();
                        await payoutService.ProcessPayoutsAsync(result.DrawId.Value);
                    }
                    else
                    {
                        _logger.LogInformation("Draw skipped: {Message}", result.Message);
                    }

                    // Wait until next month to avoid re-running
                    var nextMonth = now.AddMonths(1);
                    var nextLastDay = DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month);
                    var nextRun = new DateTime(
                        nextMonth.Year, nextMonth.Month, nextLastDay,
                        23, 55, 0, DateTimeKind.Utc);
                    var delay = nextRun - DateTime.UtcNow;
                    _logger.LogInformation("Next draw scheduled for {NextDraw}", nextRun);
                    await Task.Delay(delay, stoppingToken);
                }
                else
                {
                    // Check every hour
                    await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in draw scheduler");
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }

        _logger.LogInformation("Draw scheduler service stopped");
    }
}
