using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using WeatherDemo.Application.Abstractions;
using WeatherDemo.Application.Contracts;
using WeatherDemo.Domain.Temperatures;

namespace WeatherDemo.Infrastructure.WeatherApi;

public sealed class WeatherApiClient : IWeatherApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _httpClient;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<WeatherApiClient> _logger;

    public WeatherApiClient(HttpClient httpClient, TimeProvider timeProvider, ILogger<WeatherApiClient> logger)
    {
        _httpClient = httpClient;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<TemperatureReading?> GetTemperatureAsync(
        int cityId,
        string cityName,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.GetAsync(cityId.ToString(), cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.LogWarning("WeatherAPI returned 404 for cityId {CityId} ({City})", cityId, cityName);
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "WeatherAPI returned {StatusCode} for cityId {CityId} ({City})",
                    (int)response.StatusCode,
                    cityId,
                    cityName);
                return null;
            }

            var payload = await response.Content.ReadFromJsonAsync<WeatherApiPayload>(JsonOptions, cancellationToken);
            if (payload is null)
            {
                _logger.LogWarning("WeatherAPI returned empty body for cityId {CityId} ({City})", cityId, cityName);
                return null;
            }

            return new TemperatureReading(
                cityName,
                payload.TemperatureC,
                payload.MeasuredAtUtc,
                _timeProvider.GetUtcNow());
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("WeatherAPI request timed out for cityId {CityId} ({City})", cityId, cityName);
            return null;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "WeatherAPI request failed for cityId {CityId} ({City})", cityId, cityName);
            return null;
        }
    }
}
