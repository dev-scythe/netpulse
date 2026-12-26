using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace NetPulse;

public partial class TaskbarWidget : UserControl
{
    private AppRuntime? _runtime;
    private bool _isVertical;
    private static readonly SolidColorBrush DownloadDarkBrush = Brush("#55D6B8");
    private static readonly SolidColorBrush UploadDarkBrush = Brush("#A69AFF");
    private static readonly SolidColorBrush DownloadLightBrush = Brush("#168C77");
    private static readonly SolidColorBrush UploadLightBrush = Brush("#7563D1");
    private static readonly SolidColorBrush TextDarkBrush = Brush("#F0F4F8");
    private static readonly SolidColorBrush TextLightBrush = Brush("#17212F");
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
        using var measurement = _runtime.MeasureComponent("TaskbarWidget.UpdateDisplay");
        var sample = _runtime.Latest;
        var download = SpeedFormatter.Format(sample.DownloadBytesPerSecond);
        var upload = SpeedFormatter.Format(sample.UploadBytesPerSecond);
        var combined = SpeedFormatter.Format(sample.TotalBytesPerSecond);
        var downloadActive = sample.DownloadBytesPerSecond >= 128;
        var uploadActive = sample.UploadBytesPerSecond >= 128;

        CombinedSpeedText.Text = combined;
        var downloadBrush = _runtime.IsLightTheme ? DownloadLightBrush : DownloadDarkBrush;
        var uploadBrush = _runtime.IsLightTheme ? UploadLightBrush : UploadDarkBrush;
        var textBrush = _runtime.IsLightTheme ? TextLightBrush : TextDarkBrush;
        CombinedDownloadArrow.Stroke = downloadBrush;
        CombinedUploadArrow.Stroke = uploadBrush;
        CombinedDownloadArrow.Opacity = downloadActive ? 1.0 : 0.38;
        CombinedUploadArrow.Opacity = uploadActive ? 1.0 : 0.38;
        CombinedSpeedText.Foreground = textBrush;

        DualDownloadText.Text = download;
        DualUploadText.Text = upload;
        DualDownloadArrow.Stroke = downloadBrush;
        DualUploadArrow.Stroke = uploadBrush;
        DualDownloadArrow.Opacity = downloadActive ? 1.0 : 0.55;
        DualUploadArrow.Opacity = uploadActive ? 1.0 : 0.55;
        DualDownloadText.Foreground = CombinedSpeedText.Foreground;
        DualUploadText.Foreground = CombinedSpeedText.Foreground;
        VerticalDownloadText.Text = $"↓ {download}";
        VerticalUploadText.Text = $"↑ {upload}";
        VerticalDownloadText.Foreground = downloadBrush;
        VerticalUploadText.Foreground = uploadBrush;

        var dual = _runtime.Settings.MeterStyle == "Dual";
        CombinedLayout.Visibility = !_isVertical && !dual ? Visibility.Visible : Visibility.Collapsed;
        DualLayout.Visibility = !_isVertical && dual ? Visibility.Visible : Visibility.Collapsed;
        VerticalLayout.Visibility = _isVertical ? Visibility.Visible : Visibility.Collapsed;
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
