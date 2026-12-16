using IoTTelemetryLab.Contracts;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Models;
using Microsoft.AspNetCore.Mvc;

namespace IoTTelemetryLab.Controllers;

[ApiController]
[Route("api/devices/{deviceId:int}/readings")]
public class TelemetryController : ControllerBase
{
    private readonly ITelemetryRepository _repository;

    public TelemetryController(ITelemetryRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<ActionResult<List<ReadingResponse>>> GetAll(
        int deviceId, int take = 50, CancellationToken ct = default)
    {
        if (!await _repository.DeviceExistsAsync(deviceId, ct)) return NotFound();

        take = Math.Clamp(take, 1, 500);
        var records = await _repository.GetReadingsAsync(deviceId, take, ct);
        return records.Select(ToResponse).ToList();
    }

    [HttpGet("{readingId:int}")]
    public async Task<ActionResult<ReadingResponse>> GetById(
        int deviceId, int readingId, CancellationToken ct)
    {
        var record = await _repository.GetReadingAsync(deviceId, readingId, ct);
        if (record is null) return NotFound();
        return ToResponse(record);
    }

    [HttpPost]
    public async Task<ActionResult<ReadingResponse>> Create(
        int deviceId, CreateReadingRequest request, CancellationToken ct)
    {
        if (!await _repository.DeviceExistsAsync(deviceId, ct)) return NotFound();

        var timestamp = request.Timestamp is { } time
            ? time.Kind == DateTimeKind.Local ? time.ToUniversalTime() : DateTime.SpecifyKind(time, DateTimeKind.Utc)
            : DateTime.UtcNow;
        var record = await _repository.AddReadingAsync(deviceId, request.Value, timestamp, ct);

        return CreatedAtAction(
            nameof(GetById),
            new { deviceId, readingId = record.Id },
            ToResponse(record));
    }

    private static ReadingResponse ToResponse(TelemetryRecord r)
        => new(r.Id, r.DeviceId, r.Value, DateTime.SpecifyKind(r.Timestamp, DateTimeKind.Utc));
}
