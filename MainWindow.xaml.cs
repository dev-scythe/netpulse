using Deskband11Lib.Core;
using Deskband11Lib.Wpf;
using System.Windows;

namespace NetPulse;

public partial class MainWindow : Window
{
    public TaskbarContentHost Host { get; }

    public event EventHandler? DashboardRequested;
    public event EventHandler? ExitRequested;

    private bool _hostReleased;

    public MainWindow(AppRuntime runtime)
    {
        InitializeComponent();

        Widget.Initialize(runtime);
        Widget.OpenDashboardRequested += (_, _) => DashboardRequested?.Invoke(this, EventArgs.Empty);
        Widget.ExitRequested += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);

        Host = new TaskbarContentHost(this, Widget, new TaskbarContentHostOptions
        {
            PreferredWidth = 236,
            PreferredHeight = 44,
            Placement = TaskbarContentPlacement.BeforeNotificationArea,
            LayoutRefreshInterval = TimeSpan.FromMilliseconds(500)
        });

        Host.TaskbarEdgeChanged += (_, _) => Widget.ApplyTaskbarOrientation(Host.IsTaskbarVertical);
    }

    public Task PrepareTaskbarContentAsync() => Host.AttachWhenLayoutReadyAsync();

    public void ReleaseHost()
    {
        if (_hostReleased)
            return;

        _hostReleased = true;
        Widget.Detach();
        Host.Dispose();
    }

    protected override void OnClosed(EventArgs e)
    {
        ReleaseHost();
        base.OnClosed(e);
    }
}
