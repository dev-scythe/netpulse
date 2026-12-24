using System.Windows;
using System.Windows.Media;

namespace NetPulse;

/// <summary>
/// Lightweight WPF throughput graph with separate download and upload traces.
/// </summary>
public sealed class SpeedGraphControl : FrameworkElement
{
    private IReadOnlyList<TrafficSample> _samples = Array.Empty<TrafficSample>();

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

    protected override void OnRender(DrawingContext drawingContext)
    {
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

        var maximum = _samples.Max(sample => Math.Max(
            sample.DownloadBytesPerSecond,
            sample.UploadBytesPerSecond));
        maximum = Math.Max(maximum * 1.18, 1024d);

        var downloadPoints = BuildPoints(_samples.Select(sample => sample.DownloadBytesPerSecond), width, height, maximum);
        var uploadPoints = BuildPoints(_samples.Select(sample => sample.UploadBytesPerSecond), width, height, maximum);

        DrawTrace(drawingContext, downloadPoints, DownloadBrush, DownloadGlow);
        DrawTrace(drawingContext, uploadPoints, UploadBrush, UploadGlow);
    }

    private static Point[] BuildPoints(IEnumerable<double> values, double width, double height, double maximum)
    {
        var data = values.ToArray();
        if (data.Length == 0)
            return Array.Empty<Point>();

        return data.Select((value, index) =>
        {
            var x = data.Length == 1 ? 0 : index * width / (data.Length - 1);
            var normalized = Math.Clamp(value / maximum, 0, 1);
            var y = height - (normalized * (height - 8)) - 4;
            return new Point(x, y);
        }).ToArray();
    }

    private static void DrawTrace(DrawingContext drawingContext, IReadOnlyList<Point> points, Brush lineBrush, Brush glowBrush)
    {
        if (points.Count < 2)
            return;

        var lineGeometry = new StreamGeometry();
        using (var context = lineGeometry.Open())
        {
            context.BeginFigure(points[0], isFilled: false, isClosed: false);
            context.PolyLineTo(points.Skip(1).ToArray(), isStroked: true, isSmoothJoin: true);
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
