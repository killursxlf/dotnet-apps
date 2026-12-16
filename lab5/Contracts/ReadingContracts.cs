namespace IoTTelemetryLab.Contracts;

public record CreateReadingRequest(double Value, DateTime? Timestamp);

public record ReadingResponse(int Id, int DeviceId, double Value, DateTime Timestamp);
