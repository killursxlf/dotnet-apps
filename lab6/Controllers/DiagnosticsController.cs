using Microsoft.AspNetCore.Mvc;

namespace IoTTelemetryLab.Controllers;

[ApiController]
[Route("api/diagnostics")]
public class DiagnosticsController : ControllerBase
{
    [HttpGet("error")]
    public IActionResult ThrowError()
        => throw new InvalidOperationException("Тестовий виняток для перевірки глобального обробника.");
}
