using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HoloMouse.Core;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using Pen = System.Windows.Media.Pen;
using Brushes = System.Windows.Media.Brushes;

namespace HoloMouse.App.Overlay;

internal sealed record VisualTrailPoint(System.Windows.Point Point, double Opacity);

internal sealed class CursorOverlayVisual : FrameworkElement
{
    private CursorTheme? _theme;
    private CursorDisplayMode _mode;
    private System.Windows.Point _cursor;
    private IReadOnlyList<VisualTrailPoint> _trail = [];
    private double _dpiScale = 1;
    private TimeSpan _elapsed;
    private readonly Dictionary<string, BitmapImage?> _imageCache = new(StringComparer.OrdinalIgnoreCase);

    public void SetState(
        CursorTheme theme,
        CursorDisplayMode mode,
        System.Windows.Point cursor,
        IReadOnlyList<VisualTrailPoint> trail,
        double dpiScale,
        TimeSpan elapsed)
    {
        _theme = theme;
        _mode = mode;
        _cursor = cursor;
        _trail = trail;
        _dpiScale = dpiScale;
        _elapsed = elapsed;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (_theme is null)
        {
            return;
        }

        CursorDrawing.Draw(drawingContext, _theme, _mode, _cursor, _trail, _dpiScale, _elapsed, LoadImage);
    }

    private BitmapImage? LoadImage(string path)
    {
        if (_imageCache.TryGetValue(path, out var cached))
        {
            return cached;
        }

        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(path, UriKind.Absolute);
            image.EndInit();
            image.Freeze();
            _imageCache[path] = image;
            return image;
        }
        catch (Exception) when (File.Exists(path))
        {
            _imageCache[path] = null;
            return null;
        }
    }
}

internal static class CursorDrawing
{
    public static void Draw(
        DrawingContext dc,
        CursorTheme theme,
        CursorDisplayMode mode,
        System.Windows.Point cursor,
        IReadOnlyList<VisualTrailPoint> trail,
        double dpiScale,
        TimeSpan elapsed,
        Func<string, ImageSource?> imageLoader)
    {
        var opacity = Math.Clamp(theme.Opacity, 0.1, 1);
        dc.PushOpacity(opacity);
        var baseGlow = ThemeMath.ParseColor(theme.GlowColor, new Rgba(255, 0, 229, 255));
        var glow = theme.HueCycleEnabled
            ? ThemeMath.RotateHue(baseGlow, elapsed.TotalSeconds * theme.HueSpeed)
            : baseGlow;
        var glowColor = ToColor(glow);
        var size = theme.Size / dpiScale * ThemeMath.PulseScale(theme, elapsed);

        var trailImage = !string.IsNullOrWhiteSpace(theme.TrailAssetPath)
            ? imageLoader(theme.TrailAssetPath)
            : null;
        foreach (var point in trail)
        {
            var radius = Math.Max(2, size * 0.11 * point.Opacity);
            if (trailImage is not null)
            {
                dc.PushOpacity(point.Opacity * 0.8);
                dc.DrawImage(trailImage, new Rect(point.Point.X - radius, point.Point.Y - radius, radius * 2, radius * 2));
                dc.Pop();
            }
            else
            {
                var trailColor = glowColor;
                trailColor.A = (byte)Math.Round(150 * point.Opacity * theme.GlowIntensity);
                dc.DrawEllipse(new SolidColorBrush(trailColor), null, point.Point, radius, radius);
            }
        }

        if (mode == CursorDisplayMode.Replacement && theme.Shape == CursorShape.Imported &&
            !string.IsNullOrWhiteSpace(theme.AssetPath))
        {
            var image = imageLoader(theme.AssetPath);
            if (image is not null)
            {
                DrawGlow(dc, CursorShape.Ring, cursor, size * 0.75, 0.5, 0.5, theme, glowColor);
                var rect = new Rect(
                    cursor.X - theme.HotspotX * size,
                    cursor.Y - theme.HotspotY * size,
                    size,
                    size);
                dc.DrawImage(image, rect);
                dc.Pop();
                return;
            }
        }

        var shape = mode == CursorDisplayMode.HaloAssist ? CursorShape.Ring : theme.Shape;
        var hotspotX = mode == CursorDisplayMode.HaloAssist ? 0.5 : theme.HotspotX;
        var hotspotY = mode == CursorDisplayMode.HaloAssist ? 0.5 : theme.HotspotY;
        DrawGlow(dc, shape, cursor, size, hotspotX, hotspotY, theme, glowColor);

        var fillColor = ToColor(ThemeMath.ParseColor(theme.FillColor, new Rgba(255, 255, 255, 255)));
        var outlineColor = ToColor(ThemeMath.ParseColor(theme.OutlineColor, new Rgba(255, 3, 7, 18)));
        var fill = new SolidColorBrush(fillColor);
        Pen? outline = theme.OutlineWidth <= 0
            ? null
            : new Pen(new SolidColorBrush(outlineColor), theme.OutlineWidth / dpiScale);
        fill.Freeze();
        outline?.Freeze();
        DrawShape(dc, shape, cursor, size, hotspotX, hotspotY, fill, outline);
        dc.Pop();
    }

    private static void DrawGlow(
        DrawingContext dc,
        CursorShape shape,
        System.Windows.Point cursor,
        double size,
        double hotspotX,
        double hotspotY,
        CursorTheme theme,
        Color color)
    {
        if (theme.GlowRadius <= 0 || theme.GlowIntensity <= 0)
        {
            return;
        }

        for (var layer = 4; layer >= 1; layer--)
        {
            var layerColor = color;
            layerColor.A = (byte)Math.Round(18 * layer * theme.GlowIntensity);
            var thickness = theme.OutlineWidth + theme.GlowRadius * layer / 3.2;
            var pen = new Pen(new SolidColorBrush(layerColor), thickness);
            DrawShape(dc, shape, cursor, size, hotspotX, hotspotY, Brushes.Transparent, pen);
        }
    }

    private static void DrawShape(
        DrawingContext dc,
        CursorShape shape,
        System.Windows.Point cursor,
        double size,
        double hotspotX,
        double hotspotY,
        Brush fill,
        Pen? outline)
    {
        var left = cursor.X - hotspotX * size;
        var top = cursor.Y - hotspotY * size;
        var center = new System.Windows.Point(left + size * 0.5, top + size * 0.5);
        var isGlowPass = ReferenceEquals(fill, Brushes.Transparent) && outline is not null;
        var stroke = isGlowPass ? outline! : CreatePrimaryPen(fill, size);
        var edge = isGlowPass ? null : CreateEdgePen(outline, stroke);
        switch (shape)
        {
            case CursorShape.Arrow:
                dc.DrawGeometry(fill, outline, CreateArrowGeometry(left, top, size));
                break;
            case CursorShape.Dot:
                dc.DrawEllipse(fill, outline, center, size * 0.24, size * 0.24);
                break;
            case CursorShape.Crosshair:
                var radius = size * 0.42;
                var gap = size * 0.12;
                DrawLine(dc, edge, stroke, new System.Windows.Point(center.X - radius, center.Y),
                    new System.Windows.Point(center.X - gap, center.Y));
                DrawLine(dc, edge, stroke, new System.Windows.Point(center.X + gap, center.Y),
                    new System.Windows.Point(center.X + radius, center.Y));
                DrawLine(dc, edge, stroke, new System.Windows.Point(center.X, center.Y - radius),
                    new System.Windows.Point(center.X, center.Y - gap));
                DrawLine(dc, edge, stroke, new System.Windows.Point(center.X, center.Y + gap),
                    new System.Windows.Point(center.X, center.Y + radius));
                dc.DrawEllipse(fill, outline, center, size * 0.07, size * 0.07);
                break;
            case CursorShape.Diamond:
                dc.DrawGeometry(fill, outline, CreatePolygonGeometry(left, top, size, 4, Math.PI / 4));
                break;
            case CursorShape.Chevron:
                var chevronRadius = size * 0.36;
                DrawLine(dc, edge, stroke,
                    new System.Windows.Point(center.X - chevronRadius, center.Y - chevronRadius * 0.62),
                    new System.Windows.Point(center.X, center.Y + chevronRadius * 0.48));
                DrawLine(dc, edge, stroke,
                    new System.Windows.Point(center.X, center.Y + chevronRadius * 0.48),
                    new System.Windows.Point(center.X + chevronRadius, center.Y - chevronRadius * 0.62));
                break;
            case CursorShape.Brackets:
                DrawBrackets(dc, center, size, edge, stroke);
                break;
            case CursorShape.Bullseye:
                var bullseyeRadius = size * 0.39;
                DrawEllipse(dc, edge, stroke, center, bullseyeRadius);
                DrawEllipse(dc, edge, stroke, center, bullseyeRadius * 0.48);
                dc.DrawEllipse(fill, outline, center, size * 0.055, size * 0.055);
                break;
            case CursorShape.Triangle:
                dc.DrawGeometry(fill, outline, CreatePolygonGeometry(left, top, size, 3, -Math.PI / 2));
                break;
            case CursorShape.Hexagon:
                dc.DrawGeometry(fill, outline, CreatePolygonGeometry(left, top, size, 6, 0));
                break;
            case CursorShape.Star:
                dc.DrawGeometry(fill, outline, CreateStarGeometry(left, top, size));
                break;
            case CursorShape.Orbit:
                var orbitRadius = size * 0.31;
                DrawEllipse(dc, edge, stroke, center, orbitRadius);
                for (var orbit = 0; orbit < 3; orbit++)
                {
                    var angle = orbit * Math.PI * 2 / 3 - Math.PI / 2;
                    var satellite = new System.Windows.Point(
                        center.X + Math.Cos(angle) * orbitRadius,
                        center.Y + Math.Sin(angle) * orbitRadius);
                    dc.DrawEllipse(fill, outline, satellite, size * 0.075, size * 0.075);
                }
                dc.DrawEllipse(fill, outline, center, size * 0.055, size * 0.055);
                break;
            case CursorShape.Beacon:
                dc.DrawGeometry(fill, outline, CreateBeaconGeometry(left, top, size));
                break;
            case CursorShape.SplitRing:
                DrawSplitRing(dc, center, size, edge, stroke);
                break;
            default:
                var ringRadius = size * 0.40;
                DrawEllipse(dc, edge, stroke, center, ringRadius);
                var tick = size * 0.10;
                DrawLine(dc, edge, stroke, new System.Windows.Point(center.X - ringRadius - tick, center.Y),
                    new System.Windows.Point(center.X - ringRadius + tick, center.Y));
                DrawLine(dc, edge, stroke, new System.Windows.Point(center.X + ringRadius - tick, center.Y),
                    new System.Windows.Point(center.X + ringRadius + tick, center.Y));
                break;
        }
    }

    private static Pen CreatePrimaryPen(Brush fill, double size)
    {
        var pen = new Pen(fill, Math.Max(2, size * 0.075))
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        pen.Freeze();
        return pen;
    }

    private static Pen? CreateEdgePen(Pen? outline, Pen primary)
    {
        if (outline is null)
        {
            return null;
        }
        var edge = new Pen(outline.Brush, outline.Thickness * 2 + primary.Thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        edge.Freeze();
        return edge;
    }

    private static void DrawLine(
        DrawingContext dc,
        Pen? edge,
        Pen stroke,
        System.Windows.Point start,
        System.Windows.Point end)
    {
        if (edge is not null)
        {
            dc.DrawLine(edge, start, end);
        }
        dc.DrawLine(stroke, start, end);
    }

    private static void DrawEllipse(
        DrawingContext dc,
        Pen? edge,
        Pen stroke,
        System.Windows.Point center,
        double radius)
    {
        if (edge is not null)
        {
            dc.DrawEllipse(Brushes.Transparent, edge, center, radius, radius);
        }
        dc.DrawEllipse(Brushes.Transparent, stroke, center, radius, radius);
    }

    private static void DrawBrackets(
        DrawingContext dc,
        System.Windows.Point cursor,
        double size,
        Pen? edge,
        Pen stroke)
    {
        var radius = size * 0.35;
        var arm = size * 0.17;
        DrawLine(dc, edge, stroke, new(cursor.X - radius, cursor.Y - radius), new(cursor.X - radius + arm, cursor.Y - radius));
        DrawLine(dc, edge, stroke, new(cursor.X - radius, cursor.Y - radius), new(cursor.X - radius, cursor.Y - radius + arm));
        DrawLine(dc, edge, stroke, new(cursor.X + radius, cursor.Y - radius), new(cursor.X + radius - arm, cursor.Y - radius));
        DrawLine(dc, edge, stroke, new(cursor.X + radius, cursor.Y - radius), new(cursor.X + radius, cursor.Y - radius + arm));
        DrawLine(dc, edge, stroke, new(cursor.X - radius, cursor.Y + radius), new(cursor.X - radius + arm, cursor.Y + radius));
        DrawLine(dc, edge, stroke, new(cursor.X - radius, cursor.Y + radius), new(cursor.X - radius, cursor.Y + radius - arm));
        DrawLine(dc, edge, stroke, new(cursor.X + radius, cursor.Y + radius), new(cursor.X + radius - arm, cursor.Y + radius));
        DrawLine(dc, edge, stroke, new(cursor.X + radius, cursor.Y + radius), new(cursor.X + radius, cursor.Y + radius - arm));
    }

    private static void DrawSplitRing(
        DrawingContext dc,
        System.Windows.Point cursor,
        double size,
        Pen? edge,
        Pen stroke)
    {
        var radius = size * 0.36;
        for (var segment = 0; segment < 4; segment++)
        {
            var startAngle = segment * Math.PI / 2 + 0.18;
            var endAngle = (segment + 1) * Math.PI / 2 - 0.18;
            var start = new System.Windows.Point(
                cursor.X + Math.Cos(startAngle) * radius,
                cursor.Y + Math.Sin(startAngle) * radius);
            var end = new System.Windows.Point(
                cursor.X + Math.Cos(endAngle) * radius,
                cursor.Y + Math.Sin(endAngle) * radius);
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(start, false, false);
                context.ArcTo(end, new System.Windows.Size(radius, radius), 0, false, SweepDirection.Clockwise, true, false);
            }
            geometry.Freeze();
            if (edge is not null)
            {
                dc.DrawGeometry(null, edge, geometry);
            }
            dc.DrawGeometry(null, stroke, geometry);
        }
    }

    private static Geometry CreatePolygonGeometry(double left, double top, double size, int points, double rotation)
    {
        var geometry = new StreamGeometry();
        var center = new System.Windows.Point(left + size / 2, top + size / 2);
        var radius = size * 0.39;
        using (var context = geometry.Open())
        {
            for (var point = 0; point < points; point++)
            {
                var angle = rotation + point * Math.PI * 2 / points;
                var position = new System.Windows.Point(
                    center.X + Math.Cos(angle) * radius,
                    center.Y + Math.Sin(angle) * radius);
                if (point == 0) context.BeginFigure(position, true, true);
                else context.LineTo(position, true, false);
            }
        }
        geometry.Freeze();
        return geometry;
    }

    private static Geometry CreateStarGeometry(double left, double top, double size)
    {
        var geometry = new StreamGeometry();
        var center = new System.Windows.Point(left + size / 2, top + size / 2);
        using (var context = geometry.Open())
        {
            for (var point = 0; point < 10; point++)
            {
                var radius = point % 2 == 0 ? size * 0.40 : size * 0.18;
                var angle = -Math.PI / 2 + point * Math.PI / 5;
                var position = new System.Windows.Point(
                    center.X + Math.Cos(angle) * radius,
                    center.Y + Math.Sin(angle) * radius);
                if (point == 0) context.BeginFigure(position, true, true);
                else context.LineTo(position, true, false);
            }
        }
        geometry.Freeze();
        return geometry;
    }

    private static Geometry CreateBeaconGeometry(double left, double top, double size)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new(left + size * 0.5, top + size * 0.04), true, true);
            context.BezierTo(
                new(left + size * 0.82, top + size * 0.28),
                new(left + size * 0.74, top + size * 0.61),
                new(left + size * 0.5, top + size * 0.96), true, false);
            context.BezierTo(
                new(left + size * 0.26, top + size * 0.61),
                new(left + size * 0.18, top + size * 0.28),
                new(left + size * 0.5, top + size * 0.04), true, false);
        }
        geometry.Freeze();
        return geometry;
    }

    private static Geometry CreateArrowGeometry(double left, double top, double size)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new System.Windows.Point(left + size * 0.06, top + size * 0.04), true, true);
            context.LineTo(new System.Windows.Point(left + size * 0.10, top + size * 0.82), true, false);
            context.LineTo(new System.Windows.Point(left + size * 0.31, top + size * 0.62), true, false);
            context.LineTo(new System.Windows.Point(left + size * 0.48, top + size * 0.96), true, false);
            context.LineTo(new System.Windows.Point(left + size * 0.64, top + size * 0.87), true, false);
            context.LineTo(new System.Windows.Point(left + size * 0.47, top + size * 0.55), true, false);
            context.LineTo(new System.Windows.Point(left + size * 0.78, top + size * 0.52), true, false);
        }
        geometry.Freeze();
        return geometry;
    }

    private static Color ToColor(Rgba color) => Color.FromArgb(color.A, color.R, color.G, color.B);
}
