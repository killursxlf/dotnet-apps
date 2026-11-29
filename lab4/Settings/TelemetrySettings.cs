namespace IoTTelemetryLab.Settings;

public class TelemetrySettings
{
    public int ReadingCount { get; set; } = 50;
    public double MinValue { get; set; }
    public double MaxValue { get; set; } = 35;
    public string Direction { get; set; } = "N";
}
