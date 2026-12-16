using Microsoft.EntityFrameworkCore.Diagnostics;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Middleware;
using IoTTelemetryLab.Settings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

var csb = new SqliteConnectionStringBuilder(
    builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Не знайдено ConnectionStrings:Default в appsettings.json"));
csb.DataSource = Path.Combine(AppContext.BaseDirectory, csb.DataSource);

builder.Services.AddScoped<SqlCommandCounter>();
builder.Services.AddDbContext<AppDbContext>((services, options) => options
    .UseSqlite(csb.ConnectionString)
    .LogTo(services.GetRequiredService<SqlCommandCounter>().OnLog, [RelationalEventId.CommandExecuted]));

builder.Services.AddScoped<ITelemetryRepository, TelemetryRepository>();
builder.Services.Configure<TelemetrySettings>(builder.Configuration.GetSection("Telemetry"));
builder.Services.AddControllers();

var app = builder.Build();

await DbInitializer.InitializeAsync(app.Services);

app.UseMiddleware<RequestTimingMiddleware>();

app.Use(async (context, next) =>
{
    if (context.Request.Path == "/ping")
    {
        await context.Response.WriteAsync("pong");
        return;
    }

    await next(context);
});

app.MapControllers();

app.Run();
