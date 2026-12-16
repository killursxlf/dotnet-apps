using Microsoft.EntityFrameworkCore.Diagnostics;
using FluentValidation;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Middleware;
using IoTTelemetryLab.Settings;
using IoTTelemetryLab.Validation;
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
builder.Services.AddValidatorsFromAssemblyContaining<CreateReadingRequestValidator>();

builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

await DbInitializer.InitializeAsync(app.Services);

app.UseMiddleware<RequestTimingMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapControllers();

app.Run();
