namespace WeatherDemo.Application.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "WeatherDemo";
    public string Audience { get; set; } = "WeatherDemo.Clients";
    public string SigningKey { get; set; } = string.Empty;
}
