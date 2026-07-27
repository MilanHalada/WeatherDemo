using WeatherDemo.Domain.Temperatures;

namespace WeatherDemo.Application.Abstractions;

public interface IWeatherApiClient
{
    Task<TemperatureReading?> GetTemperatureAsync(int cityId, string cityName, CancellationToken cancellationToken);
}
