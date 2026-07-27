using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WeatherDemo.Application.Abstractions;
using WeatherDemo.Application.Scheduling;

namespace WeatherDemo.Infrastructure.Hosting;

public sealed class TemperatureRefreshBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<TemperatureRefreshBackgroundService> _logger;

    public TemperatureRefreshBackgroundService(
        IServiceScopeFactory scopeFactory,
        TimeProvider timeProvider,
        ILogger<TemperatureRefreshBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Temperature refresh background service started");

        // Catch-up on startup (e.g. after deploy or downtime).
        await SafeRefreshAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var utcNow = _timeProvider.GetUtcNow();
            var nextRefresh = TemperatureRefreshSchedule.GetNextRefreshTime(utcNow);
            var delay = nextRefresh - utcNow;

            if (delay < TimeSpan.Zero)
            {
                delay = TimeSpan.Zero;
            }

            _logger.LogInformation("Next temperature refresh scheduled at {NextRefreshUtc}", nextRefresh);

            try
            {
                await Task.Delay(delay, _timeProvider, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            await SafeRefreshAsync(stoppingToken);
        }
    }

    private async Task SafeRefreshAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var refreshService = scope.ServiceProvider.GetRequiredService<ITemperatureRefreshService>();
            await refreshService.RefreshAllAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // shutting down
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled error during temperature refresh cycle");
        }
    }
}
