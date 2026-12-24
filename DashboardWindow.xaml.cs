using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;

namespace NetPulse;

public partial class DashboardWindow : Window
{
    private readonly AppRuntime _runtime;
    private bool _initializing = true;

    public DashboardWindow(AppRuntime runtime)
    {
        InitializeComponent();
        _runtime = runtime;

        LogPeaksCheckBox.IsChecked = _runtime.Settings.LogPeaks;
        StartupCheckBox.IsChecked = _runtime.Settings.LaunchAtStartup;
        MeterStyleComboBox.SelectedValue = _runtime.Settings.MeterStyle == "Dual" ? "Dual" : "Combined";
        _initializing = false;

        _runtime.Updated += OnRuntimeUpdated;
        ApplyMeterSelectorTheme();
        RefreshDisplay();
    }

    private void OnRuntimeUpdated(object? sender, EventArgs e)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.InvokeAsync(RefreshDisplay);
            return;
        }

        RefreshDisplay();
    }

    private void RefreshDisplay()
    {
        ApplyMeterSelectorTheme();
        var sample = _runtime.Latest;
        DownloadCurrent.Text = SpeedFormatter.Format(sample.DownloadBytesPerSecond);
        UploadCurrent.Text = SpeedFormatter.Format(sample.UploadBytesPerSecond);

        var history = _runtime.GetHistory();
        SpeedGraph.SetSamples(history);
        var maximum = history.Count == 0
            ? 0
            : history.Max(item => Math.Max(item.DownloadBytesPerSecond, item.UploadBytesPerSecond));
        GraphScale.Text = $"Scale · {SpeedFormatter.Format(maximum)}";

        RefreshPeak(_runtime.Settings.DownloadPeak, PeakDownloadSpeed, PeakDownloadTime);
        RefreshPeak(_runtime.Settings.UploadPeak, PeakUploadSpeed, PeakUploadTime);
    }

    private void ApplyMeterSelectorTheme()
    {
        var light = _runtime.IsLightTheme;
        MeterStyleComboBox.Background = new System.Windows.Media.SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(light ? "#FFFFFF" : "#172334"));
        MeterStyleComboBox.Foreground = new System.Windows.Media.SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(light ? "#17212F" : "#D8E0EA"));
        MeterStyleComboBox.BorderBrush = new System.Windows.Media.SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(light ? "#B8C4D1" : "#40536B"));
        // Set both item states explicitly; WPF's default popup otherwise may inherit an unreadable system color.
        foreach (var item in MeterStyleComboBox.Items)
        {
            if (item is ComboBoxItem comboItem)
            {
                comboItem.Foreground = MeterStyleComboBox.Foreground;
                comboItem.Background = MeterStyleComboBox.Background;
            }
        }
    }

    private static void RefreshPeak(PeakRecord? peak, System.Windows.Controls.TextBlock speedText,
        System.Windows.Controls.TextBlock timeText)
    {
        if (peak is null)
        {
            speedText.Text = "—";
            timeText.Text = "No peak recorded";
            return;
        }

        speedText.Text = SpeedFormatter.Format(peak.BytesPerSecond);
        timeText.Text = peak.At.ToLocalTime().ToString("MMM d, yyyy · h:mm:ss tt");
    }

    private void MeterStyle_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_initializing && MeterStyleComboBox.SelectedValue is string style)
            _runtime.SetMeterStyle(style);
    }

    private void LogPeaks_Changed(object sender, RoutedEventArgs e)
    {
        if (!_initializing)
            _runtime.SetPeakLogging(LogPeaksCheckBox.IsChecked == true);
    }

    private void Startup_Changed(object sender, RoutedEventArgs e)
    {
        if (_initializing)
            return;

        try
        {
            _runtime.SetLaunchAtStartup(StartupCheckBox.IsChecked == true);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                $"Windows could not update the sign-in setting.\n\n{ex.Message}",
                "NetPulse", MessageBoxButton.OK, MessageBoxImage.Warning);
            _initializing = true;
            StartupCheckBox.IsChecked = _runtime.Settings.LaunchAtStartup;
            _initializing = false;
        }
    }

    private void ClearPeaks_Click(object sender, RoutedEventArgs e) => _runtime.ClearPeaks();

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    protected override void OnClosed(EventArgs e)
    {
        _runtime.Updated -= OnRuntimeUpdated;
        base.OnClosed(e);
    }
}
