using HoloMouse.Core;

namespace HoloMouse.Core.Tests;

public sealed class ThemeMathTests
{
    [Theory]
    [InlineData("#FF112233", 255, 17, 34, 51)]
    [InlineData("112233", 255, 17, 34, 51)]
    public void ParseColorSupportsArgbAndRgb(string value, byte a, byte r, byte g, byte b)
    {
        Assert.Equal(new Rgba(a, r, g, b), ThemeMath.ParseColor(value, default));
    }

    [Fact]
    public void HueRotationPreservesAlpha()
    {
        var result = ThemeMath.RotateHue(new Rgba(120, 255, 0, 0), 1d / 3);

        Assert.Equal(120, result.A);
        Assert.True(result.G > 250);
        Assert.True(result.R < 5);
    }
}
