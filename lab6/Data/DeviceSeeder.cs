using IoTTelemetryLab.Models;
using IoTTelemetryLab.Processing;
using IoTTelemetryLab.Settings;

namespace IoTTelemetryLab.Data;

public static class DeviceSeeder
{
    private static readonly string[] Directions = ["N", "E", "S", "W"];

    public static async Task<int> SeedAsync(ITelemetryRepository repository, string name,
        TelemetrySettings settings, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var raw = TelemetryGenerator.GenerateRawBatch(name, settings.ReadingCount, settings.MinValue, settings.MaxValue);
        var records = TelemetryCleaner.RemoveInvalid(raw).Select(reading => new TelemetryRecord
        {
            Value = reading.Value,
            Timestamp = reading.Timestamp,
            Direction = Directions[Random.Shared.Next(Directions.Length)]
        });

        var device = await repository.AddDeviceAsync(name, records, ct);
        return device.Records.Count;
    }
}
