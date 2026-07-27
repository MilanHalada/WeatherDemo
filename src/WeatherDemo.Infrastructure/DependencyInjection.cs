using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Extensions.Http;
using StackExchange.Redis;
using WeatherDemo.Application.Abstractions;
using WeatherDemo.Application.Options;
using WeatherDemo.Infrastructure.Hosting;
using WeatherDemo.Infrastructure.Persistence;
using WeatherDemo.Infrastructure.WeatherApi;

namespace WeatherDemo.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<WeatherApiOptions>(configuration.GetSection(WeatherApiOptions.SectionName));
        services.Configure<RedisOptions>(configuration.GetSection(RedisOptions.SectionName));

        var redisOptions = configuration.GetSection(RedisOptions.SectionName).Get<RedisOptions>() ?? new RedisOptions();

        services.AddSingleton<InMemoryTemperatureStore>();

        if (redisOptions.Enabled)
        {
            services.AddSingleton<IConnectionMultiplexer>(_ =>
                ConnectionMultiplexer.Connect(redisOptions.ConnectionString));
            services.AddSingleton<ITemperatureStore, RedisTemperatureStore>();
            services.AddSingleton<IRefreshLock, RedisRefreshLock>();
        }
        else
        {
            services.AddSingleton<ITemperatureStore>(sp => sp.GetRequiredService<InMemoryTemperatureStore>());
            services.AddSingleton<IRefreshLock, InMemoryRefreshLock>();
        }

        services.AddHttpClient<IWeatherApiClient, WeatherApiClient>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<WeatherApiOptions>>().Value;
                client.BaseAddress = new Uri(EnsureTrailingSlash(options.BaseUrl));
                client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            })
            .AddPolicyHandler((sp, _) =>
            {
                var retryCount = sp.GetRequiredService<IOptions<WeatherApiOptions>>().Value.RetryCount;
                return HttpPolicyExtensions
                    .HandleTransientHttpError()
                    .OrResult(r => r.StatusCode == HttpStatusCode.TooManyRequests)
                    .WaitAndRetryAsync(
                        retryCount,
                        attempt => TimeSpan.FromMilliseconds(200 * Math.Pow(2, attempt)));
            })
            .AddPolicyHandler(HttpPolicyExtensions
                .HandleTransientHttpError()
                .CircuitBreakerAsync(handledEventsAllowedBeforeBreaking: 5, durationOfBreak: TimeSpan.FromSeconds(30)));

        services.AddHostedService<TemperatureRefreshBackgroundService>();

        return services;
    }

    private static string EnsureTrailingSlash(string url) =>
        url.EndsWith('/') ? url : url + "/";
}
