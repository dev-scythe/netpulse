using System.Windows;
using System.Windows.Media;

namespace NetPulse;

/// <summary>
/// Lightweight WPF throughput graph with separate download and upload traces.
/// Reuses point buffers and frozen pens to avoid per-frame object churn.
/// </summary>
public sealed class SpeedGraphControl : FrameworkElement
{
    private IReadOnlyList<TrafficSample> _samples = Array.Empty<TrafficSample>();
    private Point[] _downloadPoints = Array.Empty<Point>();
    private Point[] _uploadPoints = Array.Empty<Point>();

    private static readonly Brush GridBrush = CreateBrush("#263447");
    private static readonly Brush DownloadBrush = CreateBrush("#4BD8BA");
    private static readonly Brush UploadBrush = CreateBrush("#A294FF");
    private static readonly Brush DownloadGlow = CreateBrush("#354BD8BA");
    private static readonly Brush UploadGlow = CreateBrush("#35A294FF");
    private static readonly Pen GridPen = CreatePen(GridBrush, 1);
    private static readonly Pen DownloadPen = CreateTracePen(DownloadBrush);
    private static readonly Pen UploadPen = CreateTracePen(UploadBrush);

    public void SetSamples(IReadOnlyList<TrafficSample> samples)
    {
        _samples = samples;
        InvalidateVisual();
    }

    public void ClearSamples()
    {
        _samples = Array.Empty<TrafficSample>();
        _downloadPoints = Array.Empty<Point>();
        _uploadPoints = Array.Empty<Point>();
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        var width = ActualWidth;
        var height = ActualHeight;
        if (width < 2 || height < 2)
            return;

        for (var line = 0; line <= 4; line++)
        {
            var y = Math.Round(height * line / 4d) + 0.5;
            drawingContext.DrawLine(GridPen, new Point(0, y), new Point(width, y));
        }

        var count = _samples.Count;
        if (count < 2)
            return;

        EnsurePointCapacity(count);

        var maximum = 0d;
        for (var i = 0; i < count; i++)
        {
            var sample = _samples[i];
            maximum = Math.Max(maximum, Math.Max(
                sample.DownloadBytesPerSecond,
                sample.UploadBytesPerSecond));
        }
        maximum = Math.Max(maximum * 1.18, 1024d);

        BuildPoints(_samples, _downloadPoints, download: true, width, height, maximum, count);
        BuildPoints(_samples, _uploadPoints, download: false, width, height, maximum, count);

        DrawTrace(drawingContext, _downloadPoints, count, DownloadPen, DownloadGlow);
        DrawTrace(drawingContext, _uploadPoints, count, UploadPen, UploadGlow);
    }

    private void EnsurePointCapacity(int count)
    {
        if (_downloadPoints.Length != count)
            _downloadPoints = new Point[count];
        if (_uploadPoints.Length != count)
            _uploadPoints = new Point[count];
    }

    private static void BuildPoints(
        IReadOnlyList<TrafficSample> samples,
        Point[] points,
        bool download,
        double width,
        double height,
        double maximum,
        int count)
    {
        var denominator = Math.Max(1, count - 1);
        for (var i = 0; i < count; i++)
        {
            var value = download
                ? samples[i].DownloadBytesPerSecond
                : samples[i].UploadBytesPerSecond;
            var x = i * width / denominator;
            var normalized = Math.Clamp(value / maximum, 0, 1);
            var y = height - (normalized * (height - 8)) - 4;
            points[i] = new Point(x, y);
        }
    }

    private static void DrawTrace(
        DrawingContext drawingContext,
        Point[] points,
        int count,
        Pen pen,
        Brush glowBrush)
    {
        if (count < 2)
            return;

        var lineGeometry = new StreamGeometry();
        using (var context = lineGeometry.Open())
        {
            context.BeginFigure(points[0], isFilled: false, isClosed: false);
            context.PolyLineTo(new ArraySegment<Point>(points, 1, count - 1),
                isStroked: true, isSmoothJoin: true);
        }
        lineGeometry.Freeze();

        drawingContext.DrawGeometry(null, pen, lineGeometry);
        drawingContext.DrawEllipse(glowBrush, null, points[count - 1], 6, 6);
        drawingContext.DrawEllipse(pen.Brush, null, points[count - 1], 2.4, 2.4);
    }

    private static Pen CreatePen(Brush brush, double thickness)
    {
        var pen = new Pen(brush, thickness);
        pen.Freeze();
        return pen;
    }

    private static Pen CreateTracePen(Brush brush)
    {
        var pen = new Pen(brush, 2.1)
        {
            LineJoin = PenLineJoin.Round,
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        pen.Freeze();
        return pen;
    }

    private static Brush CreateBrush(string color)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(color)!;
        brush.Freeze();
        return brush;
    }
}