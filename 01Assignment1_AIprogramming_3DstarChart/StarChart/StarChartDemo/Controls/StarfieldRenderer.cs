using System.Globalization;
using System.Windows;
using System.Windows.Media;
using StarChartDemo.Models;

namespace StarChartDemo.Controls;

/// <summary>
/// Draws the whole chart in one WPF render pass. It avoids creating thousands of
/// Ellipse and TextBlock controls each time the user rotates or zooms the chart.
/// </summary>
public sealed class StarfieldRenderer : FrameworkElement
{
    private static readonly Brush BackgroundBrush = Freeze(new SolidColorBrush(Color.FromRgb(6, 9, 20)));
    private static readonly Pen AxisPen = FreezePen(new Pen(new SolidColorBrush(Color.FromArgb(55, 95, 125, 171)), 1));
    private static readonly Typeface LabelTypeface = new("Segoe UI");
    private static readonly Dictionary<char, Brush> StarBrushes = new()
    {
        ['O'] = Freeze(new SolidColorBrush(Color.FromRgb(145, 190, 255))),
        ['B'] = Freeze(new SolidColorBrush(Color.FromRgb(174, 207, 255))),
        ['A'] = Freeze(new SolidColorBrush(Color.FromRgb(225, 233, 255))),
        ['F'] = Freeze(new SolidColorBrush(Color.FromRgb(255, 250, 224))),
        ['G'] = Freeze(new SolidColorBrush(Color.FromRgb(255, 225, 160))),
        ['K'] = Freeze(new SolidColorBrush(Color.FromRgb(255, 177, 117))),
        ['M'] = Freeze(new SolidColorBrush(Color.FromRgb(255, 131, 123))),
        ['?'] = Freeze(new SolidColorBrush(Color.FromRgb(204, 210, 225)))
    };
    private static readonly Dictionary<char, Brush> GlowBrushes = BuildGlowBrushes();
    private static readonly Brush SelectedBrush = Freeze(new SolidColorBrush(Colors.White));
    private static readonly Brush LabelBrush = Freeze(new SolidColorBrush(Color.FromRgb(225, 233, 255)));
    private static readonly Brush AxisLabelBrush = Freeze(new SolidColorBrush(Color.FromRgb(95, 125, 171)));
    private static readonly Pen DustPen = FreezePen(new Pen(new SolidColorBrush(Color.FromArgb(105, 174, 207, 255)), 1.1));

    public IReadOnlyList<Star> Stars { get; set; } = Array.Empty<Star>();
    public IReadOnlyList<Star> LabelCandidates { get; set; } = Array.Empty<Star>();
    public Star? SelectedStar { get; set; }
    public bool ShowLabels { get; set; } = true;
    public double Yaw { get; set; }
    public double Pitch { get; set; }
    public double Zoom { get; set; } = 1;
    public double PanX { get; set; }
    public double PanY { get; set; }
    public double MaxStarRadius { get; set; } = 1;
    public double DistanceLogDenominator { get; set; } = 1;
    public IReadOnlyList<(Point start, Point end)> DustStreaks { get; set; } = Array.Empty<(Point, Point)>();

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var width = ActualWidth;
        var height = ActualHeight;
        if (width < 10 || height < 10) return;

        drawingContext.DrawRectangle(BackgroundBrush, null, new Rect(0, 0, width, height));
        DrawAxes(drawingContext, width, height);
        foreach (var streak in DustStreaks)
            drawingContext.DrawLine(DustPen, streak.start, streak.end);

        foreach (var star in Stars)
        {
            var projected = ProjectStar(star);
            if (!projected.HasValue) continue;
            var item = projected.Value;
            if (!IsVisible(item.point, width, height)) continue;

            var baseRadius = Math.Clamp(2.8 - star.ApparentMagnitude * 0.22, 0.9, 3.5);
            var radius = baseRadius * item.depth;
            var spectral = GetSpectralKey(star.SpectralClass);
            if (star.ApparentMagnitude <= 1.5)
                drawingContext.DrawEllipse(GlowBrushes[spectral], null, item.point, radius * 3.4, radius * 3.4);
            drawingContext.DrawEllipse(StarBrushes[spectral], null, item.point, radius, radius);

            if (SelectedStar == star)
                drawingContext.DrawEllipse(null, new Pen(SelectedBrush, 1.4), item.point, radius + 3.5, radius + 3.5);
        }

        if (ShowLabels)
            DrawLabels(drawingContext, width, height);
    }

    public (Point point, double depth)? ProjectStar(Star star, double? zoomOverride = null,
        double? panXOverride = null, double? panYOverride = null)
    {
        var originalRadius = Math.Sqrt(star.X * star.X + star.Y * star.Y + star.Z * star.Z);
        // Log scaling spreads bright nearby stars across the chart while preserving direction.
        var displayedRadius = DistanceLogDenominator > 0 ? Math.Log(1 + originalRadius) / DistanceLogDenominator : 0;
        displayedRadius = Math.Clamp(displayedRadius, 0, 1);
        var radialScale = originalRadius > 0 ? displayedRadius / originalRadius : 0;
        var x = star.X * radialScale;
        var y = star.Y * radialScale;
        var z = star.Z * radialScale;

        var cosYaw = Math.Cos(Yaw); var sinYaw = Math.Sin(Yaw);
        var rotatedX = cosYaw * x + sinYaw * z;
        var rotatedZ = -sinYaw * x + cosYaw * z;
        var cosPitch = Math.Cos(Pitch); var sinPitch = Math.Sin(Pitch);
        var rotatedY = cosPitch * y - sinPitch * rotatedZ;
        rotatedZ = sinPitch * y + cosPitch * rotatedZ;

        const double cameraDistance = 3.2;
        var perspective = cameraDistance / Math.Max(1, cameraDistance + rotatedZ);
        var scale = Math.Min(ActualWidth, ActualHeight) * 0.40 * (zoomOverride ?? Zoom);
        var point = new Point(ActualWidth / 2 + (panXOverride ?? PanX) + rotatedX * scale * perspective,
            ActualHeight / 2 + (panYOverride ?? PanY) - rotatedY * scale * perspective);
        var depth = 1.25 - displayedRadius * 0.25;
        return (point, depth);
    }

    private void DrawAxes(DrawingContext dc, double width, double height)
    {
        var center = new Point(width / 2 + PanX, height / 2 + PanY);
        var extent = Math.Min(width, height) * 0.34;
        dc.DrawLine(AxisPen, new Point(center.X - extent, center.Y), new Point(center.X + extent, center.Y));
        dc.DrawLine(AxisPen, new Point(center.X, center.Y - extent), new Point(center.X, center.Y + extent));
        DrawSmallText(dc, "X", new Point(center.X + extent + 4, center.Y + 3));
        DrawSmallText(dc, "Y", new Point(center.X + 4, center.Y + extent + 4));
    }

    private void DrawLabels(DrawingContext dc, double width, double height)
    {
        var accepted = new List<Point>();
        foreach (var star in LabelCandidates)
        {
            var projected = ProjectStar(star);
            if (!projected.HasValue) continue;
            var item = projected.Value;
            if (!IsVisible(item.point, width, height)) continue;
            var collision = accepted.Exists(point => Math.Abs(point.X - item.point.X) < 92
                && Math.Abs(point.Y - item.point.Y) < 15);
            if (collision && SelectedStar != star) continue;

            var radius = Math.Clamp(2.8 - star.ApparentMagnitude * 0.22, 0.9, 3.5) * item.depth;
            var text = new FormattedText(star.DisplayName, CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight, LabelTypeface, 10, LabelBrush,
                VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(text, new Point(item.point.X + radius + 5, item.point.Y - 8));
            accepted.Add(item.point);
        }

        if (SelectedStar is not null && !LabelCandidates.Contains(SelectedStar))
        {
            var selected = ProjectStar(SelectedStar);
            if (selected is { } item && IsVisible(item.point, width, height))
            {
                var text = new FormattedText(SelectedStar.DisplayName, CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight, LabelTypeface, 10, LabelBrush,
                    VisualTreeHelper.GetDpi(this).PixelsPerDip);
                dc.DrawText(text, new Point(item.point.X + 8, item.point.Y - 8));
            }
        }
    }

    private void DrawSmallText(DrawingContext dc, string text, Point point)
    {
        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            LabelTypeface, 10, AxisLabelBrush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(formatted, point);
    }

    private static bool IsVisible(Point point, double width, double height) =>
        point.X >= -12 && point.Y >= -12 && point.X <= width + 12 && point.Y <= height + 12;

    private static char GetSpectralKey(string spectralClass)
    {
        foreach (var character in spectralClass)
            if (char.IsLetter(character))
                return StarBrushes.ContainsKey(char.ToUpperInvariant(character)) ? char.ToUpperInvariant(character) : '?';
        return '?';
    }

    private static Dictionary<char, Brush> BuildGlowBrushes()
    {
        var result = new Dictionary<char, Brush>();
        foreach (var entry in StarBrushes)
        {
            var color = ((SolidColorBrush)entry.Value).Color;
            result[entry.Key] = Freeze(new SolidColorBrush(Color.FromArgb(34, color.R, color.G, color.B)));
        }
        return result;
    }

    private static Brush Freeze(Brush brush)
    {
        if (brush.CanFreeze) brush.Freeze();
        return brush;
    }

    private static Pen FreezePen(Pen pen)
    {
        if (pen.CanFreeze) pen.Freeze();
        return pen;
    }
}
