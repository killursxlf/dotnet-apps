namespace IoTTelemetryLab.Contracts;

public record CreateReadingRequest(double? Value, DateTime? Timestamp);

public record ReadingResponse(int Id, int DeviceId, double Value, DateTime Timestamp);

// Якщо у файлі є інші record із варіативної частини ЛР5, залишіть їх нижче без змін
