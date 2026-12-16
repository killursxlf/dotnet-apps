using Microsoft.AspNetCore.Authorization;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Models;
using Microsoft.AspNetCore.Mvc;

namespace IoTTelemetryLab.Controllers;

[ApiController]
[Authorize]
[Route("api/stats")]
public class StatsController(ITelemetryRepository repository) : ControllerBase
{
    [HttpGet("directions")]
    public Task<List<DirectionStatistics>> GetDirections(CancellationToken ct)
        => repository.GetDirectionStatisticsAsync(ct);
}
