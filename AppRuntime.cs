using System.Windows.Threading;

namespace NetPulse;

/// <summary>Shared live state for the taskbar meter and expanded dashboard.</summary>
public sealed class AppRuntime : IDisposable
{
    private const int HistoryLimit = 60; // 60 seconds at a 1-second sample interval.
    private readonly TrafficSampler _sampler = new();
    private readonly Queue<TrafficSample> _history = new();
    private readonly DispatcherTimer _timer;
    private readonly Action<AppSettings> _saveSettings;
    private DiagnosticsLogger? _diagnostics;
    private bool _dashboardOpen;
    private bool _disposed;

    public AppSettings Settings { get; }
    public TrafficSample Latest { get; private set; } = new(DateTimeOffset.Now, 0, 0);
    public bool IsLightTheme { get; private set; } = SystemTheme.IsLight;
    public event EventHandler? Updated;
    public string? DiagnosticsLogPath => _diagnostics?.CurrentLogPath;

    public AppRuntime(AppSettings settings, Action<AppSettings> saveSettings)
    {
        Settings = settings;
        _saveSettings = saveSettings;
        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += OnTimerTick;
        _timer.Start();

        // Diagnostics are opt-in. Avoid creating the logger and its Process wrapper
        // during normal startup when diagnostics are disabled.
        if (Settings.DiagnosticsEnabled)
            StartDiagnostics();
    }

    public IReadOnlyList<TrafficSample> GetHistory() => _history.ToArray();

    public void SetMeterStyle(string style)
    {
        var normalized = style == "Dual" ? "Dual" : "Combined";
        if (Settings.MeterStyle == normalized) return;
        Settings.MeterStyle = normalized;
        _saveSettings(Settings);
        Updated?.Invoke(this, EventArgs.Empty);
    }

    public void RefreshSystemTheme()
    {
        var isLight = SystemTheme.IsLight;
        if (isLight == IsLightTheme) return;
        IsLightTheme = isLight;
        Updated?.Invoke(this, EventArgs.Empty);
    }

    public void SetDiagnosticsEnabled(bool enabled)
    {
        if (Settings.DiagnosticsEnabled == enabled) return;
        Settings.DiagnosticsEnabled = enabled;

        if (enabled)
        {
            StartDiagnostics();
        }
        else
        {
            _diagnostics?.Stop(normalExit: false);
            _diagnostics?.Dispose();
            _diagnostics = null;
        }

        _saveSettings(Settings);
        Updated?.Invoke(this, EventArgs.Empty);
    }

    private void StartDiagnostics()
    {
        _diagnostics?.Dispose();
        _diagnostics = new DiagnosticsLogger();
        _diagnostics.StartNewLog();
        if (_dashboardOpen)
            _diagnostics.RecordEvent("DashboardOpened");
    }

    public void SetDashboardOpen(bool isOpen)
    {
        if (_dashboardOpen == isOpen) return;
        _dashboardOpen = isOpen;
        _diagnostics?.RecordEvent(isOpen ? "DashboardOpened" : "DashboardClosed");
    }

    public IDisposable MeasureComponent(string componentName) =>
        _diagnostics?.MeasureComponent(componentName) ?? EmptyMeasurement.Instance;

    private sealed class EmptyMeasurement : IDisposable
    {
        public static readonly EmptyMeasurement Instance = new();
        public void Dispose() { }
    }

    public void RecordLifecycleEvent(string eventName, string? details = null) =>
        _diagnostics?.RecordEvent(eventName, details);

    public void SetLaunchAtStartup(bool enabled)
    {
        StartupManager.Apply(enabled);
        Settings.LaunchAtStartup = enabled;
        _saveSettings(Settings);
        Updated?.Invoke(this, EventArgs.Empty);
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        var now = DateTimeOffset.Now;
        Latest = _sampler.Sample(now);
        _history.Enqueue(Latest);
        while (_history.Count > HistoryLimit) _history.Dequeue();

        _diagnostics?.Capture(_dashboardOpen);
        Updated?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _timer.Stop();
        _timer.Tick -= OnTimerTick;
        _diagnostics?.Dispose();
        _diagnostics = null;
    }
}