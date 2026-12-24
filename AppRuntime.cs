using System.Windows.Threading;

namespace NetPulse;

/// <summary>
/// Shared live state for the taskbar meter and the expanded dashboard.
/// </summary>
public sealed class AppRuntime : IDisposable
{
    private const int HistoryLimit = 120; // 60 seconds at a 500 ms sample interval.
    private readonly TrafficSampler _sampler = new();
    private readonly Queue<TrafficSample> _history = new();
    private readonly DispatcherTimer _timer;
    private readonly Action<AppSettings> _saveSettings;
    private bool _disposed;

    public AppSettings Settings { get; }
    public TrafficSample Latest { get; private set; } = new(DateTimeOffset.Now, 0, 0);
    public event EventHandler? Updated;

    public AppRuntime(AppSettings settings, Action<AppSettings> saveSettings)
    {
        Settings = settings;
        _saveSettings = saveSettings;

        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };
        _timer.Tick += OnTimerTick;
        _timer.Start();
    }

    public IReadOnlyList<TrafficSample> GetHistory() => _history.ToArray();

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
        _saveSettings(Settings);
        Updated?.Invoke(this, EventArgs.Empty);
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        Latest = _sampler.Sample(DateTimeOffset.Now);
        _history.Enqueue(Latest);
        while (_history.Count > HistoryLimit)
            _history.Dequeue();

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

        if (peaksChanged)
            _saveSettings(Settings);

        Updated?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _timer.Stop();
        _timer.Tick -= OnTimerTick;
    }
}
