using WeatherDemo.Domain.Temperatures;

namespace WeatherDemo.Application.Abstractions;

public interface ITemperatureStore
{
    Task<TemperatureReading?> GetAsync(string city, CancellationToken cancellationToken);
    Task SaveAsync(TemperatureReading reading, CancellationToken cancellationToken);
}
