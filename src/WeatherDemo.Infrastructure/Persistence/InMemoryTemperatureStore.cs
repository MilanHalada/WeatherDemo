using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using WeatherDemo.Application.Abstractions;
using WeatherDemo.Domain.Temperatures;

namespace WeatherDemo.Infrastructure.Persistence;

public sealed class InMemoryTemperatureStore : ITemperatureStore
{
    private readonly ConcurrentDictionary<string, TemperatureReading> _readings = new(StringComparer.OrdinalIgnoreCase);
    private readonly ILogger<InMemoryTemperatureStore> _logger;

    public InMemoryTemperatureStore(ILogger<InMemoryTemperatureStore> logger)
    {
        _logger = logger;
    }

    public Task<TemperatureReading?> GetAsync(string city, CancellationToken cancellationToken)
    {
        _readings.TryGetValue(city, out var reading);
        return Task.FromResult(reading);
    }

    public Task SaveAsync(TemperatureReading reading, CancellationToken cancellationToken)
    {
        _readings[reading.City] = reading;
        _logger.LogDebug("Saved in-memory temperature for {City}", reading.City);
        return Task.CompletedTask;
    }

    public void Seed(TemperatureReading reading) => _readings[reading.City] = reading;
}

internal sealed record TemperatureReadingDto(
    string City,
    decimal TemperatureC,
    DateTimeOffset MeasuredAtUtc,
    DateTimeOffset RetrievedAtUtc)
{
    public static TemperatureReadingDto FromDomain(TemperatureReading reading) =>
        new(reading.City, reading.TemperatureC, reading.MeasuredAtUtc, reading.RetrievedAtUtc);

    public TemperatureReading ToDomain() =>
        new(City, TemperatureC, MeasuredAtUtc, RetrievedAtUtc);
}
