using System.Collections.Concurrent;
using WeatherDemo.Application.Abstractions;

namespace WeatherDemo.Infrastructure.Persistence;

public sealed class InMemoryRefreshLock : IRefreshLock
{
    private readonly ConcurrentDictionary<string, byte> _locks = new();
    private const string LockKey = "temperature-refresh";

    public Task<IAsyncDisposable?> TryAcquireAsync(TimeSpan lease, CancellationToken cancellationToken)
    {
        if (!_locks.TryAdd(LockKey, 0))
        {
            return Task.FromResult<IAsyncDisposable?>(null);
        }

        return Task.FromResult<IAsyncDisposable?>(new Releaser(() => _locks.TryRemove(LockKey, out _)));
    }

    private sealed class Releaser(Action release) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            release();
            return ValueTask.CompletedTask;
        }
    }
}
