namespace WeatherDemo.Application.Options;

public sealed class WeatherApiOptions
{
    public const string SectionName = "WeatherApi";

    public string BaseUrl { get; set; } = "https://nejakepocasie.net/";
    public int TimeoutSeconds { get; set; } = 5;
    public int RetryCount { get; set; } = 3;
}
