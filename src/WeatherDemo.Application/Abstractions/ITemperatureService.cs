using WeatherDemo.Application.Contracts;

namespace WeatherDemo.Application.Abstractions;

public interface ITemperatureService
{
    Task<TemperatureResponse> GetTemperatureAsync(string city, CancellationToken cancellationToken);
}
