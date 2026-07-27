namespace WeatherDemo.Application.Abstractions;

public interface ITemperatureRefreshService
{
    Task RefreshAllAsync(CancellationToken cancellationToken);
}
