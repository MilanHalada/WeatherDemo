using Microsoft.Extensions.DependencyInjection;
using WeatherDemo.Application.Abstractions;
using WeatherDemo.Application.Services;

namespace WeatherDemo.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ITemperatureService, TemperatureService>();
        services.AddScoped<ITemperatureRefreshService, TemperatureRefreshService>();
        return services;
    }
}
