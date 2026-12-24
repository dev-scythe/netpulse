using System.Windows;
using System.Windows.Controls;

namespace NetPulse;

public partial class TaskbarWidget : UserControl
{
    private AppRuntime? _runtime;

    public event EventHandler? OpenDashboardRequested;
    public event EventHandler? ExitRequested;

    public TaskbarWidget()
    {
        InitializeComponent();
    }

    public void Initialize(AppRuntime runtime)
    {
        if (_runtime is not null)
            _runtime.Updated -= OnRuntimeUpdated;

        _runtime = runtime;
        _runtime.Updated += OnRuntimeUpdated;
        UpdateDisplay();
    }

    public void Detach()
    {
        if (_runtime is not null)
            _runtime.Updated -= OnRuntimeUpdated;
        _runtime = null;
    }

    public void ApplyTaskbarOrientation(bool vertical)
    {
        HorizontalLayout.Visibility = vertical ? Visibility.Collapsed : Visibility.Visible;
        VerticalLayout.Visibility = vertical ? Visibility.Visible : Visibility.Collapsed;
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
        if (_runtime is null)
            return;

        var sample = _runtime.Latest;
        var download = SpeedFormatter.Format(sample.DownloadBytesPerSecond);
        var upload = SpeedFormatter.Format(sample.UploadBytesPerSecond);

        DownloadText.Text = download;
        UploadText.Text = upload;
        VerticalDownloadText.Text = $"↓ {download}";
        VerticalUploadText.Text = $"↑ {upload}";
    }

    private void RootButton_Click(object sender, RoutedEventArgs e) =>
        OpenDashboardRequested?.Invoke(this, EventArgs.Empty);

    private void OpenMenu_Click(object sender, RoutedEventArgs e) =>
        OpenDashboardRequested?.Invoke(this, EventArgs.Empty);

    private void ExitMenu_Click(object sender, RoutedEventArgs e) =>
        ExitRequested?.Invoke(this, EventArgs.Empty);
}
