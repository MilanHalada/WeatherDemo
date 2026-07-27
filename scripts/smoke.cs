using System.Net.Http.Headers;
using System.Net.Http.Json;

var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5080";

using var client = new HttpClient { BaseAddress = new Uri(baseUrl) };

var tokenResponse = await client.PostAsync("/api/auth/token", null);
tokenResponse.EnsureSuccessStatusCode();
var tokenPayload = await tokenResponse.Content.ReadFromJsonAsync<TokenDto>();
client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenPayload!.AccessToken);

foreach (var city in new[] { "bratislava", "praha", "budapest", "vieden" })
{
    var response = await client.GetAsync($"/api/temperature/{city}");
    var body = await response.Content.ReadAsStringAsync();
    Console.WriteLine($"{city}: {(int)response.StatusCode} {body}");
}

internal sealed record TokenDto(string AccessToken, string TokenType, int ExpiresIn);
