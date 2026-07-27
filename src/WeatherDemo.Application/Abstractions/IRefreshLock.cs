namespace WeatherDemo.Application.Abstractions;

public interface IRefreshLock
{
    Task<IAsyncDisposable?> TryAcquireAsync(TimeSpan lease, CancellationToken cancellationToken);
}
