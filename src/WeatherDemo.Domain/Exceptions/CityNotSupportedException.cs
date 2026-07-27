namespace WeatherDemo.Domain.Exceptions;

public sealed class CityNotSupportedException : Exception
{
    public string City { get; }

    public CityNotSupportedException(string city)
        : base($"City '{city}' is not supported.")
    {
        City = city;
    }
}
