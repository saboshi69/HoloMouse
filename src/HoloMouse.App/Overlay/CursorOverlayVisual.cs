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
        var outline = new Pen(new SolidColorBrush(outlineColor), Math.Max(1, theme.OutlineWidth / dpiScale));
        fill.Freeze();
        outline.Freeze();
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
        Pen outline)
    {
        var left = cursor.X - hotspotX * size;
        var top = cursor.Y - hotspotY * size;
        switch (shape)
        {
            case CursorShape.Arrow:
                dc.DrawGeometry(fill, outline, CreateArrowGeometry(left, top, size));
                break;
            case CursorShape.Dot:
                dc.DrawEllipse(fill, outline, cursor, size * 0.24, size * 0.24);
                break;
            case CursorShape.Crosshair:
                var radius = size * 0.42;
                var gap = size * 0.12;
                dc.DrawLine(outline, new System.Windows.Point(cursor.X - radius, cursor.Y),
                    new System.Windows.Point(cursor.X - gap, cursor.Y));
                dc.DrawLine(outline, new System.Windows.Point(cursor.X + gap, cursor.Y),
                    new System.Windows.Point(cursor.X + radius, cursor.Y));
                dc.DrawLine(outline, new System.Windows.Point(cursor.X, cursor.Y - radius),
                    new System.Windows.Point(cursor.X, cursor.Y - gap));
                dc.DrawLine(outline, new System.Windows.Point(cursor.X, cursor.Y + gap),
                    new System.Windows.Point(cursor.X, cursor.Y + radius));
                dc.DrawEllipse(fill, outline, cursor, size * 0.07, size * 0.07);
                break;
            default:
                var ringRadius = size * 0.40;
                dc.DrawEllipse(Brushes.Transparent, outline, cursor, ringRadius, ringRadius);
                var tick = size * 0.10;
                dc.DrawLine(outline, new System.Windows.Point(cursor.X - ringRadius - tick, cursor.Y),
                    new System.Windows.Point(cursor.X - ringRadius + tick, cursor.Y));
                dc.DrawLine(outline, new System.Windows.Point(cursor.X + ringRadius - tick, cursor.Y),
                    new System.Windows.Point(cursor.X + ringRadius + tick, cursor.Y));
                break;
        }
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
