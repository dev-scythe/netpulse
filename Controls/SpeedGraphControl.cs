using System.Windows;
using System.Windows.Media;

namespace NetPulse;

/// <summary>
/// Lightweight WPF throughput graph with separate download and upload traces.
/// </summary>
public sealed class SpeedGraphControl : FrameworkElement
{
    private IReadOnlyList<TrafficSample> _samples = Array.Empty<TrafficSample>();
    public Func<string, IDisposable>? PerformanceScopeFactory { get; set; }

    private static readonly Brush GridBrush = CreateBrush("#263447");
    private static readonly Brush DownloadBrush = CreateBrush("#4BD8BA");
    private static readonly Brush UploadBrush = CreateBrush("#A294FF");
    private static readonly Brush DownloadGlow = CreateBrush("#354BD8BA");
    private static readonly Brush UploadGlow = CreateBrush("#35A294FF");

    public void SetSamples(IReadOnlyList<TrafficSample> samples)
    {
        _samples = samples;
        InvalidateVisual();
    }

    public void ClearSamples()
    {
        _samples = Array.Empty<TrafficSample>();
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        using var measurement = PerformanceScopeFactory?.Invoke("Dashboard.GraphRender");
        base.OnRender(drawingContext);

        var width = ActualWidth;
        var height = ActualHeight;
        if (width < 2 || height < 2)
            return;

        var gridPen = new Pen(GridBrush, 1);
        gridPen.Freeze();
        for (var line = 0; line <= 4; line++)
        {
            var y = Math.Round(height * line / 4d) + 0.5;
            drawingContext.DrawLine(gridPen, new Point(0, y), new Point(width, y));
        }

        if (_samples.Count < 2)
            return;

        var maximum = 0d;
        for (var i = 0; i < _samples.Count; i++)
        {
            var sample = _samples[i];
            maximum = Math.Max(maximum, Math.Max(
                sample.DownloadBytesPerSecond,
                sample.UploadBytesPerSecond));
        }
        maximum = Math.Max(maximum * 1.18, 1024d);

        var downloadPoints = BuildPoints(_samples, download: true, width, height, maximum);
        var uploadPoints = BuildPoints(_samples, download: false, width, height, maximum);

        DrawTrace(drawingContext, downloadPoints, DownloadBrush, DownloadGlow);
        DrawTrace(drawingContext, uploadPoints, UploadBrush, UploadGlow);
    }

    private static Point[] BuildPoints(
        IReadOnlyList<TrafficSample> samples, bool download, double width, double height, double maximum)
    {
        var points = new Point[samples.Count];
        var denominator = Math.Max(1, samples.Count - 1);
        for (var i = 0; i < samples.Count; i++)
        {
            var value = download
                ? samples[i].DownloadBytesPerSecond
                : samples[i].UploadBytesPerSecond;
            var x = i * width / denominator;
            var normalized = Math.Clamp(value / maximum, 0, 1);
            var y = height - (normalized * (height - 8)) - 4;
            points[i] = new Point(x, y);
        }
        return points;
    }

    private static void DrawTrace(DrawingContext drawingContext, Point[] points, Brush lineBrush, Brush glowBrush)
    {
        if (points.Length < 2)
            return;

        var lineGeometry = new StreamGeometry();
        using (var context = lineGeometry.Open())
        {
            context.BeginFigure(points[0], isFilled: false, isClosed: false);
            context.PolyLineTo(new ArraySegment<Point>(points, 1, points.Length - 1),
                isStroked: true, isSmoothJoin: true);
        }
        lineGeometry.Freeze();

        var pen = new Pen(lineBrush, 2.1) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        pen.Freeze();
        drawingContext.DrawGeometry(null, pen, lineGeometry);
        drawingContext.DrawEllipse(glowBrush, null, points[^1], 6, 6);
        drawingContext.DrawEllipse(lineBrush, null, points[^1], 2.4, 2.4);
    }

    private static Brush CreateBrush(string color)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!;
        brush.Freeze();
        return brush;
    }
}