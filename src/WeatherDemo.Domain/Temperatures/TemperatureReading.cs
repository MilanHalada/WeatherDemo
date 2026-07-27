namespace WeatherDemo.Domain.Temperatures;

public sealed class TemperatureReading
{
    public string City { get; }
    public decimal TemperatureC { get; }
    public DateTimeOffset MeasuredAtUtc { get; }
    public DateTimeOffset RetrievedAtUtc { get; }

    public TemperatureReading(
        string city,
        decimal temperatureC,
        DateTimeOffset measuredAtUtc,
        DateTimeOffset retrievedAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(city);

        City = city;
        TemperatureC = Math.Round(temperatureC, 2, MidpointRounding.AwayFromZero);
        MeasuredAtUtc = measuredAtUtc.ToUniversalTime();
        RetrievedAtUtc = retrievedAtUtc.ToUniversalTime();
    }
}
