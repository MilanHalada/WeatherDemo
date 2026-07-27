var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var failRate = builder.Configuration.GetValue("FailRate", 0.0);
var rng = Random.Shared;

var temperatures = new Dictionary<int, decimal>
{
    [1] = 12.34m,
    [2] = 10.50m,
    [3] = 14.20m,
    [4] = 11.05m
};

app.MapGet("/{cityId:int}", (int cityId) =>
{
    if (failRate > 0 && rng.NextDouble() < failRate)
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }

    if (!temperatures.TryGetValue(cityId, out var temperature))
    {
        return Results.NotFound();
    }

    var jitter = (decimal)(rng.NextDouble() * 0.4 - 0.2);
    var value = Math.Round(temperature + jitter, 2, MidpointRounding.AwayFromZero);

    return Results.Ok(new
    {
        temperatureC = value,
        measuredAtUtc = DateTimeOffset.UtcNow
    });
});

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

app.Run();
