using System.Windows;
using System.Windows.Media;
using HoloMouse.App.Overlay;
using HoloMouse.Core;

namespace HoloMouse.Core.Tests;

public sealed class CursorDrawingTests
{
    [Theory]
    [InlineData(CursorShape.Ring)]
    [InlineData(CursorShape.Dot)]
    [InlineData(CursorShape.Crosshair)]
    [InlineData(CursorShape.Chevron)]
    [InlineData(CursorShape.Brackets)]
    [InlineData(CursorShape.Bullseye)]
    [InlineData(CursorShape.Orbit)]
    [InlineData(CursorShape.SplitRing)]
    public void CenterBasedShapeMovesWithHotspot(CursorShape shape)
    {
        var centered = DrawBounds(shape, 0.5, 0.5);
        var shifted = DrawBounds(shape, 0.25, 0.75);

        Assert.Equal(centered.X + 25, shifted.X, 3);
        Assert.Equal(centered.Y - 25, shifted.Y, 3);
        Assert.Equal(centered.Width, shifted.Width, 3);
        Assert.Equal(centered.Height, shifted.Height, 3);
    }

    [Fact]
    public void HaloAssistRingMovesWithThemeHotspot()
    {
        var centered = DrawBounds(CursorShape.Ring, 0.5, 0.5, CursorDisplayMode.HaloAssist);
        var shifted = DrawBounds(CursorShape.Ring, 0.25, 0.75, CursorDisplayMode.HaloAssist);

        Assert.Equal(centered.X + 25, shifted.X, 3);
        Assert.Equal(centered.Y - 25, shifted.Y, 3);
        Assert.Equal(centered.Width, shifted.Width, 3);
        Assert.Equal(centered.Height, shifted.Height, 3);
    }

    private static Rect DrawBounds(
        CursorShape shape,
        double hotspotX,
        double hotspotY,
        CursorDisplayMode mode = CursorDisplayMode.Replacement)
    {
        var theme = new CursorTheme
        {
            Shape = shape,
            Size = 100,
            HotspotX = hotspotX,
            HotspotY = hotspotY,
            FillColor = "#FFFFFFFF",
            OutlineWidth = 0,
            GlowRadius = 0,
            GlowIntensity = 0
        };
        var drawing = new DrawingGroup();
        using (var context = drawing.Open())
        {
            CursorDrawing.Draw(context, theme, mode, new Point(200, 200), [], 1, TimeSpan.Zero, _ => null);
        }

        return drawing.Bounds;
    }
}
