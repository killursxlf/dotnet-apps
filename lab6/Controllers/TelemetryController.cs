using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using FluentValidation;
using IoTTelemetryLab.Security;
using IoTTelemetryLab.Contracts;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Models;
using IoTTelemetryLab.Validation;
using Microsoft.AspNetCore.Mvc;

namespace IoTTelemetryLab.Controllers;

[ApiController]
[Authorize]
[Route("api/devices/{deviceId:int}/readings")]
public class TelemetryController : ControllerBase
{
    private readonly ITelemetryRepository _repository;
    private readonly IValidator<CreateReadingRequest> _validator;
    private readonly ILogger<TelemetryController> _logger;

    public TelemetryController(
        ITelemetryRepository repository,
        IValidator<CreateReadingRequest> validator,
        ILogger<TelemetryController> logger)
    {
        _repository = repository;
        _validator = validator;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<List<ReadingResponse>>> GetAll(
        int deviceId,
        [Range(1, 500, ErrorMessage = "Параметр take має бути в межах від 1 до 500.")] int take = 50,
        CancellationToken ct = default)
    {
        if (!await _repository.DeviceExistsAsync(deviceId, ct)) return NotFound();

        var records = await _repository.GetReadingsAsync(deviceId, take, ct);
        return records.Select(ToResponse).ToList();
    }

    [HttpGet("{readingId:int}")]
    public async Task<ActionResult<ReadingResponse>> GetById(int deviceId, int readingId, CancellationToken ct)
    {
        var record = await _repository.GetReadingAsync(deviceId, readingId, ct);
        if (record is null) return NotFound();
        return ToResponse(record);
    }

    [HttpPost]
    [Authorize(Policy = Policies.CanWriteReadings)]
    public async Task<ActionResult<ReadingResponse>> Create(
        int deviceId, CreateReadingRequest request, CancellationToken ct)
    {
        var validation = await _validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            validation.AddTo(ModelState);
            return ValidationProblem(ModelState);
        }

        if (!User.IsInRole(Roles.Admin) && !User.HasClaim("direction", request.Direction!))
            return Forbid();

        if (!await _repository.DeviceExistsAsync(deviceId, ct)) return NotFound();

        var timestamp = request.Timestamp is { } time
            ? time.Kind == DateTimeKind.Local ? time.ToUniversalTime() : DateTime.SpecifyKind(time, DateTimeKind.Utc)
            : DateTime.UtcNow;

        var record = await _repository.AddReadingAsync(deviceId, request.Value!.Value, timestamp, request.Direction!, ct);

        _logger.LogInformation("Додано показ {ReadingId} пристрою {DeviceId}", record.Id, deviceId);

        return CreatedAtAction(nameof(GetById), new { deviceId, readingId = record.Id }, ToResponse(record));
    }

    private static ReadingResponse ToResponse(TelemetryRecord r)
        => new(r.Id, r.DeviceId, r.Value, DateTime.SpecifyKind(r.Timestamp, DateTimeKind.Utc), r.Direction);
}
