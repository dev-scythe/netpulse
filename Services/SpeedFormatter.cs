using System.Globalization;

namespace NetPulse;

public static class SpeedFormatter
{
    private const double Kilobyte = 1024d;
    private const double Megabyte = 1024d * 1024d;

    public static string Format(double bytesPerSecond)
    {
        var safeValue = double.IsFinite(bytesPerSecond) ? Math.Max(0, bytesPerSecond) : 0;

        return safeValue >= Megabyte
            ? $"{safeValue / Megabyte:0.0} MB/s"
            : $"{safeValue / Kilobyte:0.0} KB/s";
    }

    public static string FormatNumber(double bytesPerSecond)
    {
        var safeValue = double.IsFinite(bytesPerSecond) ? Math.Max(0, bytesPerSecond) : 0;
        return safeValue >= Megabyte
            ? $"{safeValue / Megabyte:0.0}"
            : $"{safeValue / Kilobyte:0.0}";
    }

    public static string Unit(double bytesPerSecond) =>
        double.IsFinite(bytesPerSecond) && bytesPerSecond >= Megabyte ? "MB/s" : "KB/s";
}
