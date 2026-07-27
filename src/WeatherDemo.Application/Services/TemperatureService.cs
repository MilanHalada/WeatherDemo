using Microsoft.Extensions.Logging;
using WeatherDemo.Application.Abstractions;
using WeatherDemo.Application.Contracts;
using WeatherDemo.Domain.Cities;
using WeatherDemo.Domain.Exceptions;

namespace WeatherDemo.Application.Services;

public sealed class TemperatureService : ITemperatureService
{
    private readonly ITemperatureStore _store;
    private readonly ILogger<TemperatureService> _logger;

    public TemperatureService(ITemperatureStore store, ILogger<TemperatureService> logger)
    {
        _store = store;
        _logger = logger;
    }

    public async Task<TemperatureResponse> GetTemperatureAsync(string city, CancellationToken cancellationToken)
    {
        if (!SupportedCity.TryParse(city, out var supportedCity))
        {
            throw new CityNotSupportedException(city);
        }

        var reading = await _store.GetAsync(supportedCity.Name, cancellationToken);
        if (reading is null)
        {
            _logger.LogWarning("No cached temperature available for {City}", supportedCity.Name);
            throw new TemperatureUnavailableException(supportedCity.Name);
        }

        _logger.LogDebug(
            "Returning cached temperature for {City}: {TemperatureC}C measured at {MeasuredAtUtc}",
            reading.City,
            reading.TemperatureC,
            reading.MeasuredAtUtc);

        return new TemperatureResponse(reading.City, reading.TemperatureC, reading.MeasuredAtUtc);
    }
}
