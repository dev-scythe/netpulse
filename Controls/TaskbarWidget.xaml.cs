using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace NetPulse;

public partial class TaskbarWidget : UserControl
{
    private AppRuntime? _runtime;
    private bool _isVertical;
    public event EventHandler? OpenDashboardRequested;
    public event EventHandler? ExitRequested;

    public TaskbarWidget() => InitializeComponent();

    public void Initialize(AppRuntime runtime)
    {
        if (_runtime is not null) _runtime.Updated -= OnRuntimeUpdated;
        _runtime = runtime;
        _runtime.Updated += OnRuntimeUpdated;
        UpdateDisplay();
    }

    public void Detach()
    {
        if (_runtime is not null) _runtime.Updated -= OnRuntimeUpdated;
        _runtime = null;
    }

    public void ApplyTaskbarOrientation(bool vertical)
    {
        _isVertical = vertical;
        UpdateDisplay();
    }

    private void OnRuntimeUpdated(object? sender, EventArgs e)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.InvokeAsync(UpdateDisplay);
            return;
        }
        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        if (_runtime is null) return;
        var sample = _runtime.Latest;
        var download = SpeedFormatter.Format(sample.DownloadBytesPerSecond);
        var upload = SpeedFormatter.Format(sample.UploadBytesPerSecond);
        var combined = SpeedFormatter.Format(sample.TotalBytesPerSecond);
        var downloadActive = sample.DownloadBytesPerSecond >= 128;
        var uploadActive = sample.UploadBytesPerSecond >= 128;

        CombinedSpeedText.Text = combined;
        CombinedDownloadArrow.Foreground = Brush(downloadActive ? (_runtime.IsLightTheme ? "#168C77" : "#55D6B8") : (_runtime.IsLightTheme ? "#AAB4C0" : "#596575"));
        CombinedUploadArrow.Foreground = Brush(uploadActive ? (_runtime.IsLightTheme ? "#7563D1" : "#A69AFF") : (_runtime.IsLightTheme ? "#AAB4C0" : "#596575"));
        DualDownloadText.Text = $"↓ {download}";
        DualUploadText.Text = $"↑ {upload}";
        VerticalDownloadText.Text = $"↓ {download}";
        VerticalUploadText.Text = $"↑ {upload}";

        DualDownloadText.Foreground = Brush(_runtime.IsLightTheme ? "#168C77" : "#55D6B8");
        DualUploadText.Foreground = Brush(_runtime.IsLightTheme ? "#7563D1" : "#A69AFF");
        VerticalDownloadText.Foreground = DualDownloadText.Foreground;
        VerticalUploadText.Foreground = DualUploadText.Foreground;
        CombinedSpeedText.Foreground = Brush(_runtime.IsLightTheme ? "#17212F" : "#F0F4F8");

        ApplyTheme();
        var dual = _runtime.Settings.MeterStyle == "Dual";
        CombinedLayout.Visibility = !_isVertical && !dual ? Visibility.Visible : Visibility.Collapsed;
        DualLayout.Visibility = !_isVertical && dual ? Visibility.Visible : Visibility.Collapsed;
        VerticalLayout.Visibility = _isVertical ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplyTheme()
    {
        if (_runtime is null) return;
        RootBorder.Background = Brush(_runtime.IsLightTheme ? "#F3F5F8" : "#111923");
        RootBorder.BorderBrush = Brush(_runtime.IsLightTheme ? "#D6DDE6" : "#293647");
    }

    private static SolidColorBrush Brush(string color)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!;
        brush.Freeze();
        return brush;
    }

    private void RootButton_Click(object sender, RoutedEventArgs e) => OpenDashboardRequested?.Invoke(this, EventArgs.Empty);
    private void OpenMenu_Click(object sender, RoutedEventArgs e) => OpenDashboardRequested?.Invoke(this, EventArgs.Empty);
    private void ExitMenu_Click(object sender, RoutedEventArgs e) => ExitRequested?.Invoke(this, EventArgs.Empty);
}
