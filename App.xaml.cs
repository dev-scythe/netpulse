using System.Windows;
using Microsoft.Win32;

namespace NetPulse;

public partial class App : Application
{
    private AppRuntime? _runtime;
    private MainWindow? _taskbarWindow;
    private DashboardWindow? _dashboardWindow;
    private SettingsStore? _settingsStore;
    private bool _recreatingTaskbarWindow;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        _settingsStore = new SettingsStore();
        _runtime = new AppRuntime(_settingsStore.Load(), _settingsStore.Save);
        _runtime.RecordLifecycleEvent("ApplicationStartupCompleted");
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

        await CreateTaskbarWindowAsync();

        // An explicit launch from the Start menu can open the dashboard with --open.
        if (e.Args.Any(arg => string.Equals(arg, "--open", StringComparison.OrdinalIgnoreCase)))
            ShowDashboard();
    }

    private async Task CreateTaskbarWindowAsync()
    {
        if (_runtime is null)
            return;

        var window = new MainWindow(_runtime);
        _taskbarWindow = window;
        window.DashboardRequested += (_, _) => ShowDashboard();
        window.ExitRequested += (_, _) => ExitApplication();
        window.Host.TaskbarWindowRecreationRequired += OnTaskbarWindowRecreationRequired;

        await window.PrepareTaskbarContentAsync();
        window.Show();
    }

    private async void OnTaskbarWindowRecreationRequired(object? sender, EventArgs e)
    {
        if (_recreatingTaskbarWindow || _runtime is null)
            return;

        _recreatingTaskbarWindow = true;
        var oldWindow = _taskbarWindow;
        oldWindow?.ReleaseHost();
        oldWindow?.Close();

        // Explorer needs a moment to finish rebuilding its taskbar after a restart.
        await Task.Delay(900);
        await CreateTaskbarWindowAsync();
        _recreatingTaskbarWindow = false;
    }

    private void ShowDashboard()
    {
        if (_runtime is null)
            return;

        if (_dashboardWindow is null)
        {
            _dashboardWindow = new DashboardWindow(_runtime);
            _dashboardWindow.Closed += (_, _) => _dashboardWindow = null;
        }

        if (_dashboardWindow.WindowState == WindowState.Minimized)
            _dashboardWindow.WindowState = WindowState.Normal;

        _dashboardWindow.Show();
        _dashboardWindow.Activate();
    }

    private void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (_runtime is not null)
            Dispatcher.BeginInvoke(new Action(_runtime.RefreshSystemTheme));
    }

    private void ExitApplication()
    {
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        _runtime?.RecordLifecycleEvent("ApplicationExitRequested");
        _runtime?.Dispose();
        _dashboardWindow?.Close();
        _taskbarWindow?.ReleaseHost();
        _taskbarWindow?.Close();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        _runtime?.RecordLifecycleEvent("ApplicationExit");
        _runtime?.Dispose();
        base.OnExit(e);
    }
}
