namespace WeatherDemo.Application.Contracts;

public sealed record TemperatureResponse(
    string City,
    decimal TemperatureC,
    DateTimeOffset MeasuredAtUtc);
