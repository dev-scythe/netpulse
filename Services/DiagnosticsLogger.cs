using System.Diagnostics;
using System.IO;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;

namespace NetPulse;

/// <summary>
/// Opt-in advanced diagnostics. Captures process, CLR, native GUI-resource and lifecycle data.
/// No network destinations, browsing activity, or personal files are collected.
/// </summary>
public sealed class DiagnosticsLogger : IDisposable
{
    private static readonly TimeSpan SampleInterval = TimeSpan.FromSeconds(5);
    private const int RetainedSessions = 10;
    private const int MaxLogBytes = 5 * 1024 * 1024;
    private readonly Process _process = Process.GetCurrentProcess();
    private readonly string _directory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NetPulse", "Diagnostics");
    private readonly string _markerPath;
    private readonly string _sessionId = Guid.NewGuid().ToString("N");
    private DateTime _lastSampleUtc = DateTime.MinValue;
    private long _lastAllocatedBytes;
    private DateTime _lastAllocationSampleUtc = DateTime.MinValue;
    private bool _disposed;

    public string? CurrentLogPath { get; private set; }
    public bool IsEnabled => !string.IsNullOrWhiteSpace(CurrentLogPath);

    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, ComponentTotals> _componentTotals = new();

    public IDisposable MeasureComponent(string componentName) =>
        IsEnabled && !_disposed ? new ComponentMeasurement(this, componentName) : EmptyMeasurement.Instance;

    private void AddComponentMeasurement(string name, double elapsedMs, double cpuMs, long allocatedBytes)
    {
        _componentTotals.AddOrUpdate(name,
            _ => new ComponentTotals(1, elapsedMs, cpuMs, allocatedBytes),
            (_, previous) => new ComponentTotals(previous.Calls + 1,
                previous.ElapsedMs + elapsedMs, previous.ThreadCpuMs + cpuMs,
                previous.AllocatedBytes + allocatedBytes));
    }

    private void FlushComponentMeasurements(bool dashboardOpen)
    {
        foreach (var pair in _componentTotals.ToArray())
        {
            if (!_componentTotals.TryRemove(pair.Key, out var item)) continue;
            var details = $"Component={pair.Key};Calls={item.Calls};ElapsedMs={item.ElapsedMs:F2};ThreadCpuMs={item.ThreadCpuMs:F2};AllocatedKB={item.AllocatedBytes / 1024d:F2};AverageMs={item.ElapsedMs / Math.Max(1, item.Calls):F3};AverageAllocatedKB={item.AllocatedBytes / 1024d / Math.Max(1, item.Calls):F3}";
            WriteRow("ComponentPerformance", details, dashboardOpen, includeMetrics: true);
        }
    }

    private sealed record ComponentTotals(long Calls, double ElapsedMs, double ThreadCpuMs, long AllocatedBytes);

    private sealed class ComponentMeasurement : IDisposable
    {
        private readonly DiagnosticsLogger _owner;
        private readonly string _name;
        private readonly long _started = Stopwatch.GetTimestamp();
        private readonly long _allocated = GC.GetAllocatedBytesForCurrentThread();
        private readonly long _threadCpu = CurrentThreadCpuTicks();
        private bool _disposed;

        public ComponentMeasurement(DiagnosticsLogger owner, string name)
        {
            _owner = owner;
            _name = name;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            var elapsed = Stopwatch.GetElapsedTime(_started).TotalMilliseconds;
            var allocated = Math.Max(0, GC.GetAllocatedBytesForCurrentThread() - _allocated);
            var cpu = Math.Max(0, CurrentThreadCpuTicks() - _threadCpu) / 10_000d;
            _owner.AddComponentMeasurement(_name, elapsed, cpu, allocated);
        }
    }

    private sealed class EmptyMeasurement : IDisposable
    {
        public static readonly EmptyMeasurement Instance = new();
        public void Dispose() { }
    }

    private static long CurrentThreadCpuTicks()
    {
        if (!GetThreadTimes(GetCurrentThread(), out _, out _, out var kernel, out var user)) return 0;
        return ToLong(kernel) + ToLong(user);
    }

    private static long ToLong(System.Runtime.InteropServices.ComTypes.FILETIME value) =>
        ((long)(uint)value.dwHighDateTime << 32) | (uint)value.dwLowDateTime;

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentThread();

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetThreadTimes(IntPtr thread,
        out System.Runtime.InteropServices.ComTypes.FILETIME creation,
        out System.Runtime.InteropServices.ComTypes.FILETIME exit,
        out System.Runtime.InteropServices.ComTypes.FILETIME kernel,
        out System.Runtime.InteropServices.ComTypes.FILETIME user);


    public DiagnosticsLogger()
    {
        _markerPath = Path.Combine(_directory, "session-active.marker");
    }

    public void StartNewLog()
    {
        Directory.CreateDirectory(_directory);
        RotateOldLogs();
        CurrentLogPath = Path.Combine(_directory,
            $"NetPulse-advanced-{DateTime.Now:yyyyMMdd-HHmmss}-{_sessionId[..8]}.csv");
        _lastSampleUtc = DateTime.MinValue;
        _lastAllocatedBytes = GC.GetTotalAllocatedBytes(false);
        _lastAllocationSampleUtc = DateTime.UtcNow;

        var previousUnclean = File.Exists(_markerPath);
        File.WriteAllText(_markerPath, _sessionId);
        WriteHeader();
        RecordEvent("ApplicationStarted", $"PreviousSessionUnclean={previousUnclean}");
        RecordEvent("Environment",
            $"AppVersion={GetAppVersion()};Windows={Environment.OSVersion};Runtime={RuntimeInformation.FrameworkDescription};ProcessArchitecture={RuntimeInformation.ProcessArchitecture}");
    }

    public void RecordEvent(string eventName, string? details = null)
    {
        if (!IsEnabled || _disposed) return;
        WriteRow(eventName, details ?? string.Empty, dashboardOpen: false, includeMetrics: true);
    }

    public void Capture(bool dashboardOpen)
    {
        if (_disposed || !IsEnabled) return;
        var now = DateTime.UtcNow;
        if (now - _lastSampleUtc < SampleInterval) return;
        _lastSampleUtc = now;
        FlushComponentMeasurements(dashboardOpen);
        WriteRow("Sample", string.Empty, dashboardOpen, includeMetrics: true);
    }

    public void Stop(bool normalExit)
    {
        if (IsEnabled)
        {
            FlushComponentMeasurements(false);
            RecordEvent(normalExit ? "ApplicationExiting" : "ApplicationStopping");
            CurrentLogPath = null;
        }

        try
        {
            if (File.Exists(_markerPath))
                File.Delete(_markerPath);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private void WriteHeader()
    {
        File.WriteAllText(CurrentLogPath!,
            "TimestampLocal,SessionId,Event,Details,DashboardOpen,WorkingSetMB,PrivateBytesMB,VirtualMemoryMB,ManagedHeapMB,ManagedCommittedMB,LargeObjectHeapMB,TotalAllocatedMB,AllocationRateMBPerSec,Gen0Collections,Gen1Collections,Gen2Collections,ThreadCount,HandleCount,GdiObjects,UserObjects" +
            Environment.NewLine);
    }

    private void WriteRow(string eventName, string details, bool dashboardOpen, bool includeMetrics)
    {
        if (string.IsNullOrWhiteSpace(CurrentLogPath)) return;
        try
        {
            _process.Refresh();
            var gc = GC.GetGCMemoryInfo();
            var allocated = GC.GetTotalAllocatedBytes(false);
            var nowUtc = DateTime.UtcNow;
            var elapsed = Math.Max(0.001, (nowUtc - _lastAllocationSampleUtc).TotalSeconds);
            var allocationRate = Math.Max(0, allocated - _lastAllocatedBytes) / 1048576d / elapsed;
            _lastAllocatedBytes = allocated;
            _lastAllocationSampleUtc = nowUtc;

            var values = new[]
            {
                DateTime.Now.ToString("O", CultureInfo.InvariantCulture),
                _sessionId,
                Csv(eventName),
                Csv(details),
                dashboardOpen ? "1" : "0",
                Mb(_process.WorkingSet64),
                Mb(_process.PrivateMemorySize64),
                Mb(_process.VirtualMemorySize64),
                Mb(GC.GetTotalMemory(false)),
                Mb(gc.TotalCommittedBytes),
                Mb(gc.GenerationInfo.Length > 2 ? gc.GenerationInfo[2].SizeAfterBytes : 0),
                Mb(allocated),
                includeMetrics ? allocationRate.ToString("F3", CultureInfo.InvariantCulture) : "0",
                GC.CollectionCount(0).ToString(CultureInfo.InvariantCulture),
                GC.CollectionCount(1).ToString(CultureInfo.InvariantCulture),
                GC.CollectionCount(2).ToString(CultureInfo.InvariantCulture),
                _process.Threads.Count.ToString(CultureInfo.InvariantCulture),
                _process.HandleCount.ToString(CultureInfo.InvariantCulture),
                GetGuiResourceCount(0).ToString(CultureInfo.InvariantCulture),
                GetGuiResourceCount(1).ToString(CultureInfo.InvariantCulture)
            };
            File.AppendAllText(CurrentLogPath, string.Join(",", values) + Environment.NewLine);
            if (new FileInfo(CurrentLogPath).Length > MaxLogBytes)
                RotateCurrentLog();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            Debug.WriteLine($"NetPulse advanced diagnostics write failed: {ex.Message}");
        }
    }

    private void RotateCurrentLog()
    {
        var oldPath = CurrentLogPath!;
        var nextPath = Path.Combine(_directory,
            $"NetPulse-advanced-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..8]}.csv");
        CurrentLogPath = nextPath;
        WriteHeader();
        RecordEvent("LogRotated", $"PreviousLog={Path.GetFileName(oldPath)}");
        RotateOldLogs();
    }

    private void RotateOldLogs()
    {
        try
        {
            var files = new DirectoryInfo(_directory)
                .GetFiles("NetPulse-advanced-*.csv")
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .ToList();
            foreach (var file in files.Skip(RetainedSessions - 1))
                file.Delete();
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static string GetAppVersion() =>
        Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "unknown";

    private static string Mb(long bytes) =>
        (bytes / 1048576d).ToString("F2", CultureInfo.InvariantCulture);

    private static string Csv(string value) =>
        "\"" + value.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";

    private int GetGuiResourceCount(uint flag)
    {
        try { return GetGuiResources(_process.Handle, flag); }
        catch { return 0; }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetGuiResources(IntPtr hProcess, uint uiFlags);

    public void Dispose()
    {
        if (_disposed) return;
        Stop(normalExit: true);
        _disposed = true;
        _process.Dispose();
    }
}
