using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace NetPulse;

/// <summary>Low-frequency, opt-in process diagnostics. Writes one CSV row every five seconds.</summary>
public sealed class DiagnosticsLogger : IDisposable
{
    private static readonly TimeSpan SampleInterval = TimeSpan.FromSeconds(5);
    private readonly Process _process = Process.GetCurrentProcess();
    private readonly string _directory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NetPulse", "Diagnostics");
    private DateTime _lastSampleUtc = DateTime.MinValue;
    private bool _disposed;

    public string? CurrentLogPath { get; private set; }

    public void StartNewLog()
    {
        Directory.CreateDirectory(_directory);
        CurrentLogPath = Path.Combine(_directory,
            $"NetPulse-diagnostics-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        File.WriteAllText(CurrentLogPath,
            "TimestampLocal,DashboardOpen,WorkingSetMB,PrivateBytesMB,ManagedHeapMB,Gen0Collections,Gen1Collections,Gen2Collections,ThreadCount,HandleCount" + Environment.NewLine);
        _lastSampleUtc = DateTime.MinValue;
    }

    public void Stop()
    {
        CurrentLogPath = null;
    }

    public void Capture(bool dashboardOpen)
    {
        if (_disposed || string.IsNullOrWhiteSpace(CurrentLogPath)) return;
        var nowUtc = DateTime.UtcNow;
        if (nowUtc - _lastSampleUtc < SampleInterval) return;
        _lastSampleUtc = nowUtc;

        try
        {
            _process.Refresh();
            var workingSetMb = _process.WorkingSet64 / 1048576d;
            var privateMb = _process.PrivateMemorySize64 / 1048576d;
            var managedMb = GC.GetTotalMemory(forceFullCollection: false) / 1048576d;
            var threads = _process.Threads.Count;
            var handles = _process.HandleCount;
            var line = string.Join(",", new[]
            {
                DateTime.Now.ToString("O", CultureInfo.InvariantCulture),
                dashboardOpen ? "1" : "0",
                workingSetMb.ToString("F2", CultureInfo.InvariantCulture),
                privateMb.ToString("F2", CultureInfo.InvariantCulture),
                managedMb.ToString("F2", CultureInfo.InvariantCulture),
                GC.CollectionCount(0).ToString(CultureInfo.InvariantCulture),
                GC.CollectionCount(1).ToString(CultureInfo.InvariantCulture),
                GC.CollectionCount(2).ToString(CultureInfo.InvariantCulture),
                threads.ToString(CultureInfo.InvariantCulture),
                handles.ToString(CultureInfo.InvariantCulture)
            });
            File.AppendAllText(CurrentLogPath, line + Environment.NewLine);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Debug.WriteLine($"NetPulse diagnostics write failed: {ex.Message}");
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _process.Dispose();
    }
}
