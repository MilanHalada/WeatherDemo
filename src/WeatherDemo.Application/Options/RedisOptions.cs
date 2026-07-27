namespace WeatherDemo.Application.Options;

public sealed class RedisOptions
{
    public const string SectionName = "Redis";

    public string ConnectionString { get; set; } = "localhost:6379";
    public string KeyPrefix { get; set; } = "weatherdemo";
    public bool Enabled { get; set; } = true;
}
