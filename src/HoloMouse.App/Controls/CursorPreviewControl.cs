using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using HoloMouse.App.Overlay;
using HoloMouse.Core;
using Color = System.Windows.Media.Color;

namespace HoloMouse.App.Controls;

public sealed class CursorPreviewControl : FrameworkElement
{
    public static readonly DependencyProperty ThemeProperty = DependencyProperty.Register(
        nameof(Theme), typeof(CursorTheme), typeof(CursorPreviewControl),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty DisplayModeProperty = DependencyProperty.Register(
        nameof(DisplayMode), typeof(CursorDisplayMode), typeof(CursorPreviewControl),
        new FrameworkPropertyMetadata(CursorDisplayMode.Replacement, FrameworkPropertyMetadataOptions.AffectsRender));

    private readonly DispatcherTimer _timer;
    private readonly DateTime _started = DateTime.UtcNow;

    public CursorPreviewControl()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += (_, _) => InvalidateVisual();
        Loaded += (_, _) => _timer.Start();
        Unloaded += (_, _) => _timer.Stop();
    }

    public CursorTheme? Theme
    {
        get => (CursorTheme?)GetValue(ThemeProperty);
        set => SetValue(ThemeProperty, value);
    }

    public CursorDisplayMode DisplayMode
    {
        get => (CursorDisplayMode)GetValue(DisplayModeProperty);
        set => SetValue(DisplayModeProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var dark = new SolidColorBrush(Color.FromRgb(12, 18, 34));
        var light = new SolidColorBrush(Color.FromRgb(208, 220, 240));
        dc.DrawRectangle(dark, null, new Rect(0, 0, ActualWidth, ActualHeight));
        dc.DrawRectangle(light, null, new Rect(ActualWidth / 2, 0, ActualWidth / 2, ActualHeight));
        dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(34, 255, 255, 255)), null,
            new Rect(0, ActualHeight * 0.62, ActualWidth, ActualHeight * 0.38));
        if (Theme is null)
        {
            return;
        }

        var cursor = new System.Windows.Point(ActualWidth / 2, ActualHeight / 2);
        CursorDrawing.Draw(dc, Theme, DisplayMode, cursor, [], 1,
            DateTime.UtcNow - _started, LoadImage);
    }

    private static ImageSource? LoadImage(string path)
    {
        try
        {
            var image = new System.Windows.Media.Imaging.BitmapImage();
            image.BeginInit();
            image.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(path, UriKind.Absolute);
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch
        {
            return null;
        }
    }
}
