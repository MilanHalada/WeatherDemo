using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using WeatherDemo.Api.Tools;
using WeatherDemo.Application.Contracts;
using WeatherDemo.Domain.Temperatures;
using WeatherDemo.Infrastructure.Persistence;

namespace WeatherDemo.IntegrationTests;

public class TemperatureApiTests : IClassFixture<TemperatureApiFactory>
{
    private readonly TemperatureApiFactory _factory;

    public TemperatureApiTests(TemperatureApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetTemperature_WithoutToken_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/temperature/bratislava");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetTemperature_UnsupportedCity_Returns404()
    {
        var client = CreateAuthenticatedClient();
        var response = await client.GetAsync("/api/temperature/berlin");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetTemperature_SupportedCity_ReturnsCachedValue()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var store = scope.ServiceProvider.GetRequiredService<InMemoryTemperatureStore>();
            store.Seed(new TemperatureReading(
                "bratislava",
                12.30m,
                DateTimeOffset.Parse("2026-02-13T08:55:00Z"),
                DateTimeOffset.UtcNow));
        }

        var client = CreateAuthenticatedClient();
        var response = await client.GetAsync("/api/temperature/bratislava");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<TemperatureResponse>(
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        body.Should().NotBeNull();
        body!.City.Should().Be("bratislava");
        body.TemperatureC.Should().Be(12.30m);
        body.MeasuredAtUtc.Should().Be(DateTimeOffset.Parse("2026-02-13T08:55:00Z"));
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/health");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        var token = DevJwtFactory.CreateToken(
            "WeatherDemo",
            "WeatherDemo.Clients",
            "WeatherDemo_Dev_Signing_Key_Change_Me_32+");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}

public sealed class TemperatureApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IHostedService>();

            services.Configure<WeatherDemo.Application.Options.RedisOptions>(options =>
            {
                options.Enabled = false;
            });
        });

        builder.UseSetting("Redis:Enabled", "false");
        builder.UseSetting("WeatherApi:BaseUrl", "http://localhost:5055/");
        builder.UseSetting("Jwt:SigningKey", "WeatherDemo_Dev_Signing_Key_Change_Me_32+");
        builder.UseSetting("Jwt:Issuer", "WeatherDemo");
        builder.UseSetting("Jwt:Audience", "WeatherDemo.Clients");
    }
}
