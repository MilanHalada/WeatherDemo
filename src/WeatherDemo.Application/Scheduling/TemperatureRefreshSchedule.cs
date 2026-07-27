namespace WeatherDemo.Application.Scheduling;

/// <summary>
/// WeatherAPI exposes a potentially new temperature only at 09:00 and 16:00 UTC.
/// </summary>
public static class TemperatureRefreshSchedule
{
    public static readonly TimeOnly[] RefreshTimesUtc =
    [
        new(9, 0),
        new(16, 0)
    ];

    public static DateTimeOffset GetCurrentWindowStart(DateTimeOffset utcNow)
    {
        utcNow = utcNow.ToUniversalTime();
        var today = DateOnly.FromDateTime(utcNow.UtcDateTime);

        DateTimeOffset? latest = null;
        foreach (var time in RefreshTimesUtc)
        {
            var candidate = new DateTimeOffset(today.ToDateTime(time, DateTimeKind.Utc));
            if (candidate <= utcNow && (latest is null || candidate > latest))
            {
                latest = candidate;
            }
        }

        if (latest is not null)
        {
            return latest.Value;
        }

        var yesterday = today.AddDays(-1);
        var lastYesterday = RefreshTimesUtc[^1];
        return new DateTimeOffset(yesterday.ToDateTime(lastYesterday, DateTimeKind.Utc));
    }

    public static DateTimeOffset GetNextRefreshTime(DateTimeOffset utcNow)
    {
        utcNow = utcNow.ToUniversalTime();
        var today = DateOnly.FromDateTime(utcNow.UtcDateTime);

        foreach (var time in RefreshTimesUtc)
        {
            var candidate = new DateTimeOffset(today.ToDateTime(time, DateTimeKind.Utc));
            if (candidate > utcNow)
            {
                return candidate;
            }
        }

        var tomorrow = today.AddDays(1);
        return new DateTimeOffset(tomorrow.ToDateTime(RefreshTimesUtc[0], DateTimeKind.Utc));
    }

    public static bool NeedsRefresh(DateTimeOffset? lastRetrievedAtUtc, DateTimeOffset utcNow)
    {
        var windowStart = GetCurrentWindowStart(utcNow);
        return lastRetrievedAtUtc is null || lastRetrievedAtUtc.Value < windowStart;
    }
}
