using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WeatherDemo.Application.Abstractions;
using WeatherDemo.Application.Contracts;

namespace WeatherDemo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/temperature")]
[Produces("application/json")]
public sealed class TemperatureController : ControllerBase
{
    private readonly ITemperatureService _temperatureService;
    private readonly ILogger<TemperatureController> _logger;

    public TemperatureController(ITemperatureService temperatureService, ILogger<TemperatureController> logger)
    {
        _temperatureService = temperatureService;
        _logger = logger;
    }

    /// <summary>
    /// Returns the last known temperature
    /// </summary>
    [HttpGet("{city}")]
    [ProducesResponseType(typeof(TemperatureResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<TemperatureResponse>> GetTemperature(
        [FromRoute] [Required] string city,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Temperature requested for city {City}", city);
        var response = await _temperatureService.GetTemperatureAsync(city, cancellationToken);
        return Ok(response);
    }
}
