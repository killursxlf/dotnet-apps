namespace IoTTelemetryLab.Data;

public class SqlCommandCounter
{
    private int _count;

    public int Count => Volatile.Read(ref _count);

    public void Reset() => Interlocked.Exchange(ref _count, 0);

    public void OnLog(string _) => Interlocked.Increment(ref _count);
}
