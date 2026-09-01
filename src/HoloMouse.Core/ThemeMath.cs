namespace HoloMouse.Core;

public readonly record struct Rgba(byte A, byte R, byte G, byte B);

public static class ThemeMath
{
    public static Rgba ParseColor(string? value, Rgba fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        var hex = value.Trim().TrimStart('#');
        try
        {
            return hex.Length switch
            {
                6 => new Rgba(255,
                    Convert.ToByte(hex[0..2], 16),
                    Convert.ToByte(hex[2..4], 16),
                    Convert.ToByte(hex[4..6], 16)),
                8 => new Rgba(
                    Convert.ToByte(hex[0..2], 16),
                    Convert.ToByte(hex[2..4], 16),
                    Convert.ToByte(hex[4..6], 16),
                    Convert.ToByte(hex[6..8], 16)),
                _ => fallback
            };
        }
        catch (FormatException)
        {
            return fallback;
        }
    }

    public static Rgba RotateHue(Rgba color, double turns)
    {
        var r = color.R / 255d;
        var g = color.G / 255d;
        var b = color.B / 255d;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var delta = max - min;
        var lightness = (max + min) / 2;
        var saturation = delta == 0 ? 0 : delta / (1 - Math.Abs(2 * lightness - 1));
        double hue = 0;
        if (delta != 0)
        {
            hue = max == r
                ? ((g - b) / delta) % 6
                : max == g
                    ? (b - r) / delta + 2
                    : (r - g) / delta + 4;
            hue /= 6;
        }

        hue = ((hue + turns) % 1 + 1) % 1;
        var c = (1 - Math.Abs(2 * lightness - 1)) * saturation;
        var x = c * (1 - Math.Abs((hue * 6) % 2 - 1));
        var m = lightness - c / 2;
        var (rr, gg, bb) = (hue * 6) switch
        {
            < 1 => (c, x, 0d),
            < 2 => (x, c, 0d),
            < 3 => (0d, c, x),
            < 4 => (0d, x, c),
            < 5 => (x, 0d, c),
            _ => (c, 0d, x)
        };

        return new Rgba(color.A,
            (byte)Math.Round((rr + m) * 255),
            (byte)Math.Round((gg + m) * 255),
            (byte)Math.Round((bb + m) * 255));
    }

    public static double PulseScale(CursorTheme theme, TimeSpan elapsed) =>
        theme.PulseEnabled
            ? 1 + Math.Sin(elapsed.TotalSeconds * Math.PI * 2 * theme.PulseSpeed) * 0.08
            : 1;
}
