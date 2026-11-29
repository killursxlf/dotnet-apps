using IoTTelemetryLab.Models;
using Microsoft.EntityFrameworkCore;

namespace IoTTelemetryLab.Data;

public class TelemetryRepository(AppDbContext context) : ITelemetryRepository
{
    public Task<Device> AddDeviceAsync(string name, CancellationToken ct = default)
        => AddDeviceAsync(name, [], ct);

    public async Task<Device> AddDeviceAsync(string name, IEnumerable<TelemetryRecord> readings,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        ValidateName(name);
        var device = new Device { Name = name, Records = readings.ToList() };
        context.Devices.Add(device);
        await context.SaveChangesAsync(ct);
        return device;
    }

    public async Task AddReadingsAsync(int deviceId, IEnumerable<TelemetryRecord> readings,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var records = readings.ToList();
        foreach (var record in records)
            record.DeviceId = deviceId;

        context.Records.AddRange(records);
        await context.SaveChangesAsync(ct);
    }

    public Task<List<Device>> GetAllDevicesAsync(CancellationToken ct = default)
        => context.Devices.AsNoTracking().OrderBy(d => d.Id).ToListAsync(ct);

    public Task<Device?> GetDeviceWithRecordsAsync(int id, CancellationToken ct = default)
        => context.Devices.AsNoTracking()
            .Include(d => d.Records)
            .FirstOrDefaultAsync(d => d.Id == id, ct);

    public Task<int> CountRecordsAsync(int deviceId, CancellationToken ct = default)
        => context.Records.CountAsync(r => r.DeviceId == deviceId, ct);

    public Task<List<DeviceSummary>> GetSummariesAsync(CancellationToken ct = default)
        => context.Devices.OrderBy(d => d.Id)
            .Select(d => new DeviceSummary(d.Id, d.Name, d.Records.Count))
            .ToListAsync(ct);

    public async Task<bool> RenameDeviceAsync(int id, string newName, CancellationToken ct = default)
    {
        var device = await context.Devices.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (device is null) return false;

        ValidateName(newName);
        device.Name = newName;
        await context.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteDeviceAsync(int id, CancellationToken ct = default)
    {
        var device = await context.Devices.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (device is null) return false;

        context.Devices.Remove(device);
        await context.SaveChangesAsync(ct);
        return true;
    }

    public Task<List<DirectionStatistics>> GetDirectionStatisticsAsync(CancellationToken ct = default)
        => context.Records
            .Where(r => r.Direction != "")
            .GroupBy(r => r.Direction)
            .OrderByDescending(g => g.Average(r => r.Value))
            .ThenBy(g => g.Key)
            .Select(g => new DirectionStatistics(g.Key, g.Count(), g.Average(r => r.Value)))
            .ToListAsync(ct);

    public Task<List<DeviceDirectionSummary>> GetDeviceDirectionSummariesAsync(string direction,
        CancellationToken ct = default)
        => context.Devices.OrderBy(d => d.Id)
            .Select(d => new DeviceDirectionSummary(
                d.Id,
                d.Name,
                d.Records.Count(r => r.Direction == direction),
                d.Records.Where(r => r.Direction == direction).Average(r => (double?)r.Value)))
            .ToListAsync(ct);

    private static void ValidateName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Length, Device.MaxNameLength, nameof(name));
    }
}
