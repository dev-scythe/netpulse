namespace NetPulse;

public sealed class AppSettings
{
    public bool LaunchAtStartup { get; set; }
    public bool DiagnosticsEnabled { get; set; }
    public string MeterStyle { get; set; } = "Combined";
}

public readonly record struct TrafficSample(
    DateTimeOffset At,
    double DownloadBytesPerSecond,
    double UploadBytesPerSecond)
{
    public double TotalBytesPerSecond => DownloadBytesPerSecond + UploadBytesPerSecond;
}
