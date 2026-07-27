using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using WeatherDemo.Api.Tools;
using WeatherDemo.Application.Options;

namespace WeatherDemo.Api.Controllers;

/// <summary>
/// Development-only helper for issuing JWT tokens. Disabled outside Development.
/// </summary>
[ApiController]
[Route("api/auth")]
[ApiExplorerSettings(IgnoreApi = false)]
public sealed class AuthController : ControllerBase
{
    private readonly JwtOptions _jwt;
    private readonly IHostEnvironment _environment;

    public AuthController(IOptions<JwtOptions> jwt, IHostEnvironment environment)
    {
        _jwt = jwt.Value;
        _environment = environment;
    }

    /// <summary>
    /// Issues bearer token for local testing.
    /// </summary>
    [HttpPost("token")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<TokenResponse> CreateToken()
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        var token = DevJwtFactory.CreateToken(_jwt.Issuer, _jwt.Audience, _jwt.SigningKey);
        return Ok(new TokenResponse(token, "Bearer", (int)TimeSpan.FromHours(8).TotalSeconds));
    }

    public sealed record TokenResponse(string AccessToken, string TokenType, int ExpiresIn);
}
