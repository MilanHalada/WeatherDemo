namespace WeatherDemo.Domain.Cities;

public sealed class SupportedCity
{
    public int Id { get; }
    public string Name { get; }

    private SupportedCity(int id, string name)
    {
        Id = id;
        Name = name;
    }

    public static readonly SupportedCity Bratislava = new(1, "bratislava");
    public static readonly SupportedCity Praha = new(2, "praha");
    public static readonly SupportedCity Budapest = new(3, "budapest");
    public static readonly SupportedCity Vieden = new(4, "vieden");

    public static IReadOnlyList<SupportedCity> All { get; } =
    [
        Bratislava,
        Praha,
        Budapest,
        Vieden
    ];

    public static bool TryParse(string cityName, out SupportedCity city)
    {
        city = All.FirstOrDefault(c =>
            string.Equals(c.Name, cityName, StringComparison.OrdinalIgnoreCase))!;

        return city is not null;
    }

    public override string ToString() => Name;
}
