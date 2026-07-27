using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using WeatherDemo.Application.Abstractions;
using WeatherDemo.Application.Options;

namespace WeatherDemo.Infrastructure.Persistence;

public sealed class RedisRefreshLock : IRefreshLock
{
    private readonly IConnectionMultiplexer _redis;
    private readonly RedisOptions _options;
    private readonly ILogger<RedisRefreshLock> _logger;

    public RedisRefreshLock(
        IConnectionMultiplexer redis,
        IOptions<RedisOptions> options,
        ILogger<RedisRefreshLock> logger)
    {
        _redis = redis;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IAsyncDisposable?> TryAcquireAsync(TimeSpan lease, CancellationToken cancellationToken)
    {
        var key = $"{_options.KeyPrefix}:lock:temperature-refresh";
        var token = Guid.NewGuid().ToString("N");
        var db = _redis.GetDatabase();

        try
        {
            var acquired = await db.StringSetAsync(key, token, lease, When.NotExists);
            if (!acquired)
            {
                return null;
            }

            return new RedisLease(db, key, token, _logger);
        }
        catch (RedisException ex)
        {
            _logger.LogError(ex, "Failed to acquire Redis refresh lock");
            return null;
        }
    }

    private sealed class RedisLease(
        IDatabase db,
        string key,
        string token,
        ILogger logger) : IAsyncDisposable
    {
        private static readonly LuaScript ReleaseScript = LuaScript.Prepare(
            """
            if redis.call('get', @key) == @token then
                return redis.call('del', @key)
            else
                return 0
            end
            """);

        public async ValueTask DisposeAsync()
        {
            try
            {
                await db.ScriptEvaluateAsync(ReleaseScript, new { key, token });
            }
            catch (RedisException ex)
            {
                logger.LogWarning(ex, "Failed to release Redis refresh lock");
            }
        }
    }
}
