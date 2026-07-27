namespace WeatherDemo.Domain.Exceptions;

public sealed class TemperatureUnavailableException : Exception
{
    public string City { get; }

    public TemperatureUnavailableException(string city)
        : base($"No temperature reading is available for city '{city}'.")
    {
        City = city;
    }
}
