using System.Text;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Settings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

Console.OutputEncoding = Encoding.UTF8;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Потрібно задати ConnectionStrings:Default.");
var sqlite = new SqliteConnectionStringBuilder(connectionString);
sqlite.DataSource = Path.GetFullPath(sqlite.DataSource, AppContext.BaseDirectory);

builder.Services.AddSingleton<SqlCommandCounter>();
builder.Services.AddDbContext<AppDbContext>((services, options) => options
    .UseSqlite(sqlite.ConnectionString)
    .LogTo(services.GetRequiredService<SqlCommandCounter>().OnLog, [RelationalEventId.CommandExecuted]));
builder.Services.AddScoped<ITelemetryRepository, TelemetryRepository>();
builder.Services.Configure<TelemetrySettings>(builder.Configuration.GetSection("Telemetry"));

using var host = builder.Build();
await using var scope = host.Services.CreateAsyncScope();
using var cancellation = new CancellationTokenSource();
ConsoleCancelEventHandler cancel = (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

Console.CancelKeyPress += cancel;
try
{
    await RunDemoAsync(scope.ServiceProvider, cancellation.Token);
}
catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
{
    Console.WriteLine("Роботу скасовано.");
    Environment.ExitCode = 130;
}
finally
{
    Console.CancelKeyPress -= cancel;
}

static async Task RunDemoAsync(IServiceProvider services, CancellationToken ct)
{
    var repository = services.GetRequiredService<ITelemetryRepository>();
    var settings = services.GetRequiredService<IOptions<TelemetrySettings>>().Value;
    var counter = services.GetRequiredService<SqlCommandCounter>();
    await services.GetRequiredService<AppDbContext>().Database.MigrateAsync(ct);

    Console.WriteLine("Лабораторна робота №4, варіант 8. Телеметрія швидкості вітру.");
    if ((await repository.GetAllDevicesAsync(ct)).Count == 0)
    {
        foreach (var name in new[] { "sensor-07", "sensor-12", "sensor-19" })
        {
            var saved = await DeviceSeeder.SeedAsync(repository, name, settings, ct);
            Console.WriteLine($"Створено '{name}'. Згенеровано: {settings.ReadingCount}, збережено: {saved}");
        }
    }

    Console.WriteLine("\n--- N+1 ---");
    counter.Reset();
    var devices = await repository.GetAllDevicesAsync(ct);
    foreach (var device in devices)
        Console.WriteLine($"  {device.Name}: {await repository.CountRecordsAsync(device.Id, ct)}");
    Console.WriteLine($"  SQL-команд: {counter.Count}");

    Console.WriteLine("\n--- Проєкція ---");
    counter.Reset();
    var summaries = await repository.GetSummariesAsync(ct);
    foreach (var summary in summaries)
        Console.WriteLine($"  {summary.Name}: {summary.RecordsCount}");
    Console.WriteLine($"  SQL-команд: {counter.Count}");

    Console.WriteLine("\n--- Include ---");
    counter.Reset();
    if (summaries.FirstOrDefault() is { } first &&
        await repository.GetDeviceWithRecordsAsync(first.Id, ct) is { } deviceWithRecords)
        Console.WriteLine($"  '{deviceWithRecords.Name}': показів {deviceWithRecords.Records.Count}");
    else
        Console.WriteLine("  Пристроїв немає.");
    Console.WriteLine($"  SQL-команд: {counter.Count}");

    Console.WriteLine("\n--- CRUD ---");
    var temporary = await repository.AddDeviceAsync($"temp-{Guid.NewGuid():N}", ct);
    Console.WriteLine($"  Створено пристрій [{temporary.Id}].");
    try
    {
        Console.WriteLine($"  Перейменовано: {await repository.RenameDeviceAsync(temporary.Id, $"{temporary.Name}-renamed", ct)}");
    }
    finally
    {
        // Clean up the demonstration device even if the user cancels the run.
        Console.WriteLine($"  Видалено: {await repository.DeleteDeviceAsync(temporary.Id, CancellationToken.None)}");
    }

    Console.WriteLine("\n--- А. Статистика за напрямками вітру ---");
    var directions = await repository.GetDirectionStatisticsAsync(ct);
    if (directions.Count == 0)
        Console.WriteLine("  Немає показів із заданим напрямком.");
    foreach (var entry in directions)
        Console.WriteLine($"  {entry.Direction}: показів {entry.RecordsCount}, середня швидкість {entry.AverageSpeed:F2} м/с");

    var direction = settings.Direction.Trim().ToUpperInvariant();
    Console.WriteLine($"\n--- Б. Покази за напрямком {direction} для кожного пристрою ---");
    counter.Reset();
    var directionSummaries = await repository.GetDeviceDirectionSummariesAsync(direction, ct);
    if (directionSummaries.Count == 0)
        Console.WriteLine("  Пристроїв немає.");
    foreach (var summary in directionSummaries)
    {
        var average = summary.AverageSpeed is double speed ? $"{speed:F2} м/с" : "немає даних";
        Console.WriteLine($"  [{summary.Id}] {summary.Name}: показів {summary.RecordsCount}, середня швидкість {average}");
    }
    Console.WriteLine($"  SQL-команд: {counter.Count}");
}
