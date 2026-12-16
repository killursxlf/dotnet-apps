namespace IoTTelemetryLab.Contracts;

public record CreateReadingRequest(double? Value, DateTime? Timestamp, string? Direction);

public record ReadingResponse(int Id, int DeviceId, double Value, DateTime Timestamp, string Direction);
