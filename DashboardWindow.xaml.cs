using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using Microsoft.Win32;
using System.IO;
using System.Windows.Media;

namespace NetPulse;

public partial class DashboardWindow : Window
{
    private readonly AppRuntime _runtime;
    private bool _initializing = true;
    private bool _refreshPending;
    private bool? _appliedThemeIsLight;

    private static readonly Brush LightSelectorBackground = CreateFrozenBrush("#FFFFFF");
    private static readonly Brush DarkSelectorBackground = CreateFrozenBrush("#172334");
    private static readonly Brush LightSelectorForeground = CreateFrozenBrush("#17212F");
    private static readonly Brush DarkSelectorForeground = CreateFrozenBrush("#D8E0EA");
    private static readonly Brush LightSelectorBorder = CreateFrozenBrush("#B8C4D1");
    private static readonly Brush DarkSelectorBorder = CreateFrozenBrush("#40536B");

    public DashboardWindow(AppRuntime runtime)
    {
        InitializeComponent();
        _runtime = runtime;
        _runtime.SetDashboardOpen(true);

        StartupCheckBox.IsChecked = _runtime.Settings.LaunchAtStartup;
        DiagnosticsCheckBox.IsChecked = _runtime.Settings.DiagnosticsEnabled;
        MeterStyleComboBox.SelectedValue = _runtime.Settings.MeterStyle == "Dual" ? "Dual" : "Combined";
        _initializing = false;

        _runtime.Updated += OnRuntimeUpdated;
        ApplyMeterSelectorTheme();
        RefreshDisplay();
    }

    private static Brush CreateFrozenBrush(string color)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!;
        brush.Freeze();
        return brush;
    }

    private void OnRuntimeUpdated(object? sender, EventArgs e)
    {
        if (!Dispatcher.CheckAccess())
        {
            // Avoid queuing multiple UI refreshes if updates arrive faster than the
            // dispatcher can process them.
            if (_refreshPending)
                return;

            _refreshPending = true;
            _ = Dispatcher.InvokeAsync(() =>
            {
                _refreshPending = false;
                RefreshDisplay();
            });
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
    }

    private void ApplyMeterSelectorTheme()
    {
        var light = _runtime.IsLightTheme;
        if (_appliedThemeIsLight == light)
            return;

        _appliedThemeIsLight = light;
        var background = light ? LightSelectorBackground : DarkSelectorBackground;
        var foreground = light ? LightSelectorForeground : DarkSelectorForeground;

        MeterStyleComboBox.Background = background;
        MeterStyleComboBox.Foreground = foreground;
        MeterStyleComboBox.BorderBrush = light ? LightSelectorBorder : DarkSelectorBorder;

        // Set both item states explicitly; WPF's default popup otherwise may inherit an unreadable system color.
        foreach (var item in MeterStyleComboBox.Items)
        {
            if (item is ComboBoxItem comboItem)
            {
                comboItem.Foreground = foreground;
                comboItem.Background = background;
            }
        }
    }

    private void MeterStyle_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_initializing && MeterStyleComboBox.SelectedValue is string style)
            _runtime.SetMeterStyle(style);
    }

    private void Diagnostics_Changed(object sender, RoutedEventArgs e)
    {
        if (!_initializing)
            _runtime.SetDiagnosticsEnabled(DiagnosticsCheckBox.IsChecked == true);
    }

    private void ExportDiagnostics_Click(object sender, RoutedEventArgs e)
    {
        var logPath = _runtime.DiagnosticsLogPath;
        if (!_runtime.Settings.DiagnosticsEnabled || string.IsNullOrWhiteSpace(logPath) || !File.Exists(logPath))
        {
            MessageBox.Show(this, "Enable diagnostics and let NetPulse collect a few samples first.",
                "NetPulse diagnostics", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Export NetPulse diagnostics",
            FileName = $"NetPulse-advanced-diagnostics-{DateTime.Now:yyyyMMdd-HHmmss}.csv",
            DefaultExt = ".csv",
            Filter = "CSV files (*.csv)|*.csv"
        };
        if (dialog.ShowDialog(this) == true)
        {
            try
            {
                File.Copy(logPath, dialog.FileName, overwrite: true);
                MessageBox.Show(this, "Diagnostics exported successfully.",
                    "NetPulse diagnostics", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this, $"Could not export diagnostics.\n\n{ex.Message}",
                    "NetPulse diagnostics", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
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

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    protected override void OnClosed(EventArgs e)
    {
        _runtime.Updated -= OnRuntimeUpdated;
        _runtime.SetDashboardOpen(false);
        base.OnClosed(e);
    }
}
