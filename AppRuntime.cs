using System.Windows.Threading;

namespace NetPulse;

/// <summary>Shared live state for the taskbar meter and expanded dashboard.</summary>
public sealed class AppRuntime : IDisposable
{
    private const int HistoryLimit = 60; // 60 seconds at a 1-second sample interval.
    private static readonly TimeSpan PeakSaveInterval = TimeSpan.FromSeconds(10);
    private readonly TrafficSampler _sampler = new();
    private readonly Queue<TrafficSample> _history = new();
    private readonly DispatcherTimer _timer;
    private readonly Action<AppSettings> _saveSettings;
    private DateTimeOffset _lastPeakSaveAt = DateTimeOffset.MinValue;
    private bool _peakSavePending;
    private bool _disposed;

    public AppSettings Settings { get; }
    public TrafficSample Latest { get; private set; } = new(DateTimeOffset.Now, 0, 0);
    public bool IsLightTheme { get; private set; } = SystemTheme.IsLight;
    public event EventHandler? Updated;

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

    public void SetPeakLogging(bool enabled)
    {
        Settings.LogPeaks = enabled;
        _saveSettings(Settings);
        Updated?.Invoke(this, EventArgs.Empty);
    }

    public void SetLaunchAtStartup(bool enabled)
    {
        StartupManager.Apply(enabled);
        Settings.LaunchAtStartup = enabled;
        _saveSettings(Settings);
        Updated?.Invoke(this, EventArgs.Empty);
    }

    public void ClearPeaks()
    {
        Settings.DownloadPeak = null;
        Settings.UploadPeak = null;
        _peakSavePending = false;
        _saveSettings(Settings);
        Updated?.Invoke(this, EventArgs.Empty);
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        var now = DateTimeOffset.Now;
        Latest = _sampler.Sample(now);
        _history.Enqueue(Latest);
        while (_history.Count > HistoryLimit) _history.Dequeue();

        var peaksChanged = false;
        if (Settings.LogPeaks)
        {
            if (Latest.DownloadBytesPerSecond > (Settings.DownloadPeak?.BytesPerSecond ?? 0))
            {
                Settings.DownloadPeak = new PeakRecord(Latest.DownloadBytesPerSecond, Latest.At);
                peaksChanged = true;
            }
            if (Latest.UploadBytesPerSecond > (Settings.UploadPeak?.BytesPerSecond ?? 0))
            {
                Settings.UploadPeak = new PeakRecord(Latest.UploadBytesPerSecond, Latest.At);
                peaksChanged = true;
            }
        }

        if (peaksChanged) _peakSavePending = true;
        if (_peakSavePending && now - _lastPeakSaveAt >= PeakSaveInterval)
        {
            _saveSettings(Settings);
            _lastPeakSaveAt = now;
            _peakSavePending = false;
        }
        Updated?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _timer.Stop();
        _timer.Tick -= OnTimerTick;
        if (_peakSavePending) _saveSettings(Settings);
    }
}
