using Microsoft.Extensions.Logging;
using WeatherDemo.Application.Abstractions;
using WeatherDemo.Application.Scheduling;
using WeatherDemo.Domain.Cities;

namespace WeatherDemo.Application.Services;

public sealed class TemperatureRefreshService : ITemperatureRefreshService
{
    private readonly IWeatherApiClient _weatherApiClient;
    private readonly ITemperatureStore _store;
    private readonly IRefreshLock _refreshLock;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<TemperatureRefreshService> _logger;

    public TemperatureRefreshService(
        IWeatherApiClient weatherApiClient,
        ITemperatureStore store,
        IRefreshLock refreshLock,
        TimeProvider timeProvider,
        ILogger<TemperatureRefreshService> logger)
    {
        _weatherApiClient = weatherApiClient;
        _store = store;
        _refreshLock = refreshLock;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task RefreshAllAsync(CancellationToken cancellationToken)
    {
        await using var lease = await _refreshLock.TryAcquireAsync(TimeSpan.FromMinutes(2), cancellationToken);
        if (lease is null)
        {
            _logger.LogInformation("Skipping temperature refresh; another instance holds the lock");
            return;
        }

        var utcNow = _timeProvider.GetUtcNow();
        _logger.LogInformation(
            "Starting temperature refresh for window starting at {WindowStartUtc}",
            TemperatureRefreshSchedule.GetCurrentWindowStart(utcNow));

        foreach (var city in SupportedCity.All)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var existing = await _store.GetAsync(city.Name, cancellationToken);
                if (!TemperatureRefreshSchedule.NeedsRefresh(existing?.RetrievedAtUtc, utcNow))
                {
                    _logger.LogDebug("Temperature for {City} is already fresh for the current window", city.Name);
                    continue;
                }

                var reading = await _weatherApiClient.GetTemperatureAsync(city.Id, city.Name, cancellationToken);
                if (reading is null)
                {
                    _logger.LogWarning(
                        "WeatherAPI did not return temperature for {City}; keeping last known value",
                        city.Name);
                    continue;
                }

                await _store.SaveAsync(reading, cancellationToken);
                _logger.LogInformation(
                    "Updated temperature for {City} to {TemperatureC}C (measured {MeasuredAtUtc})",
                    reading.City,
                    reading.TemperatureC,
                    reading.MeasuredAtUtc);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex,
                    "Failed to refresh temperature for {City}; keeping last known value",
                    city.Name);
            }
        }
    }
}
