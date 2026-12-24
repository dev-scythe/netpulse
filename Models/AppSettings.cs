namespace NetPulse;

public sealed class AppSettings
{
    public bool LogPeaks { get; set; }
    public bool LaunchAtStartup { get; set; }
    public string MeterStyle { get; set; } = "Combined";
    public PeakRecord? DownloadPeak { get; set; }
    public PeakRecord? UploadPeak { get; set; }
}

public sealed record PeakRecord(double BytesPerSecond, DateTimeOffset At);

public readonly record struct TrafficSample(
    DateTimeOffset At,
    double DownloadBytesPerSecond,
    double UploadBytesPerSecond)
{
    public double TotalBytesPerSecond => DownloadBytesPerSecond + UploadBytesPerSecond;
}
