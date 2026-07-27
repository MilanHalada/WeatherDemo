using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using WeatherDemo.Application.Abstractions;
using WeatherDemo.Application.Options;
using WeatherDemo.Application.Scheduling;
using WeatherDemo.Domain.Temperatures;

namespace WeatherDemo.Infrastructure.Persistence;

public sealed class RedisTemperatureStore : ITemperatureStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IConnectionMultiplexer _redis;
    private readonly InMemoryTemperatureStore _localCache;
    private readonly RedisOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RedisTemperatureStore> _logger;

    public RedisTemperatureStore(
        IConnectionMultiplexer redis,
        InMemoryTemperatureStore localCache,
        IOptions<RedisOptions> options,
        TimeProvider timeProvider,
        ILogger<RedisTemperatureStore> logger)
    {
        _redis = redis;
        _localCache = localCache;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<TemperatureReading?> GetAsync(string city, CancellationToken cancellationToken)
    {
        var utcNow = _timeProvider.GetUtcNow();
        var local = await _localCache.GetAsync(city, cancellationToken);
        if (local is not null && !TemperatureRefreshSchedule.NeedsRefresh(local.RetrievedAtUtc, utcNow))
        {
            return local;
        }

        try
        {
            var db = _redis.GetDatabase();
            var value = await db.StringGetAsync(BuildKey(city));
            if (value.IsNullOrEmpty)
            {
                return local;
            }

            var dto = JsonSerializer.Deserialize<TemperatureReadingDto>(value!, JsonOptions);
            if (dto is null)
            {
                return local;
            }

            var reading = dto.ToDomain();
            await _localCache.SaveAsync(reading, cancellationToken);
            return reading;
        }
        catch (RedisException ex)
        {
            _logger.LogError(ex, "Failed to read temperature for {City} from Redis", city);
            return local;
        }
    }

    public async Task SaveAsync(TemperatureReading reading, CancellationToken cancellationToken)
    {
        await _localCache.SaveAsync(reading, cancellationToken);

        try
        {
            var db = _redis.GetDatabase();
            var payload = JsonSerializer.Serialize(TemperatureReadingDto.FromDomain(reading), JsonOptions);
            await db.StringSetAsync(BuildKey(reading.City), payload);
            _logger.LogDebug("Persisted temperature for {City} to Redis", reading.City);
        }
        catch (RedisException ex)
        {
            _logger.LogError(ex,
                "Failed to persist temperature for {City} to Redis; local cache was updated",
                reading.City);
        }
    }

    private string BuildKey(string city) => $"{_options.KeyPrefix}:temperature:{city.ToLowerInvariant()}";
}
