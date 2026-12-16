using IoTTelemetryLab.Contracts;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Models;
using Microsoft.AspNetCore.Mvc;

namespace IoTTelemetryLab.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DevicesController : ControllerBase
{
    private readonly ITelemetryRepository _repository;

    public DevicesController(ITelemetryRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<ActionResult<List<DeviceSummary>>> GetAll(CancellationToken ct)
        => await _repository.GetSummariesAsync(ct);

    [HttpGet("direction-stats")]
    public Task<List<DeviceDirectionSummary>> GetDirectionStats(
        [FromQuery] string direction = "N", CancellationToken ct = default)
        => _repository.GetDeviceDirectionSummariesAsync(direction.Trim().ToUpperInvariant(), ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DeviceSummary>> GetById(int id, CancellationToken ct)
    {
        var summary = await _repository.GetSummaryAsync(id, ct);
        if (summary is null) return NotFound();
        return summary;
    }

    [HttpPost]
    public async Task<ActionResult<DeviceSummary>> Create(DeviceNameRequest request, CancellationToken ct)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest("Назва пристрою не може бути порожньою.");
        }

        if (name.Length > Device.MaxNameLength)
            return BadRequest("Назва пристрою задовга.");

        if (await _repository.DeviceNameExistsAsync(name, ct: ct))
        {
            return Conflict($"Пристрій '{name}' уже існує.");
        }

        var device = await _repository.AddDeviceAsync(name, ct);
        var response = new DeviceSummary(device.Id, device.Name, 0);

        return CreatedAtAction(nameof(GetById), new { id = device.Id }, response);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Rename(int id, DeviceNameRequest request, CancellationToken ct)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest("Назва пристрою не може бути порожньою.");
        }

        if (name.Length > Device.MaxNameLength)
            return BadRequest("Назва пристрою задовга.");

        if (await _repository.DeviceNameExistsAsync(name, id, ct))
        {
            return Conflict($"Пристрій '{name}' уже існує.");
        }

        var found = await _repository.RenameDeviceAsync(id, name, ct);
        if (!found) return NotFound();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var deleted = await _repository.DeleteDeviceAsync(id, ct);
        if (!deleted) return NotFound();
        return NoContent();
    }
}
