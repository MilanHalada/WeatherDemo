namespace WeatherDemo.Application.Contracts;

public sealed record WeatherApiPayload(
    decimal TemperatureC,
    DateTimeOffset MeasuredAtUtc);
