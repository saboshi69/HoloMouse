using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using HoloMouse.App.Services;
using HoloMouse.Core;
using Brushes = System.Windows.Media.Brushes;

namespace HoloMouse.App.Overlay;

internal sealed class CursorOverlayWindow : Window
{
    private static readonly TimeSpan WindowRefreshInterval = TimeSpan.FromSeconds(5);
    private readonly Func<OverlaySnapshot> _snapshotProvider;
    private readonly Action<string?> _activeProfileChanged;
    private readonly CursorOverlayVisual _visual = new();
    private readonly NativeCursorTrackingLoop _nativeTracking = new();
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly List<TrailSample> _trail = [];
    private nint _handle;
    private CursorProfile? _profile;
    private CursorTheme? _theme;
    private string? _reportedProfile;
    private NativeMethods.Point _cursor;
    private bool _cursorValid;
    private TimeSpan? _lastForegroundCheck;
    private TimeSpan _lastMovement;
    private TimeSpan _lastRender;
    private TimeSpan _lastWindowRefresh;
    private double _lastDpiScale = 1;
    private long _recoveryVersion;
    private bool _renderInvalidated = true;

    public CursorOverlayWindow(Func<OverlaySnapshot> snapshotProvider, Action<string?> activeProfileChanged)
    {
        _snapshotProvider = snapshotProvider;
        _activeProfileChanged = activeProfileChanged;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Focusable = false;
        IsHitTestVisible = false;
        Content = _visual;
        Width = 1;
        Height = 1;

        SourceInitialized += OnSourceInitialized;
        _timer = new DispatcherTimer(DispatcherPriority.Send)
        {
            Interval = TimeSpan.FromMilliseconds(25)
        };
        _timer.Tick += OnTick;
        _timer.Start();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _handle = new WindowInteropHelper(this).Handle;
        var style = NativeMethods.GetWindowLongPtr(_handle, NativeMethods.GwlExStyle).ToInt64();
        style |= NativeMethods.WsExTransparent | NativeMethods.WsExToolWindow | NativeMethods.WsExNoActivate;
        NativeMethods.SetWindowLongPtr(_handle, NativeMethods.GwlExStyle, new nint(style));
        HwndSource.FromHwnd(_handle)?.AddHook(WindowProc);
        Hide();
    }

    private nint WindowProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == NativeMethods.WmMouseActivate)
        {
            handled = true;
            return NativeMethods.MaNoActivate;
        }
        if (message == NativeMethods.WmNchittest)
        {
            handled = true;
            return NativeMethods.HtTransparent;
        }
        return 0;
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed;
        var snapshot = _snapshotProvider();
        if (snapshot.RecoveryVersion != _recoveryVersion)
        {
            _recoveryVersion = snapshot.RecoveryVersion;
            ResetAfterIdle();
        }
        if (_lastForegroundCheck is null || now - _lastForegroundCheck >= TimeSpan.FromMilliseconds(100))
        {
            RefreshProfile(snapshot);
            _lastForegroundCheck = now;
        }

        if (snapshot.Paused || snapshot.SessionLocked || _profile is null || _theme is null)
        {
            SetTimerInterval(snapshot.Paused || snapshot.SessionLocked ? 100 : 25);
            HideOverlay();
            return;
        }

        if (snapshot.Configuration.Settings.HideWhenSystemCursorHidden)
        {
            var info = new NativeMethods.CursorInfo { CbSize = Marshal.SizeOf<NativeMethods.CursorInfo>() };
            if (!NativeMethods.GetCursorInfo(ref info) || (info.Flags & NativeMethods.CursorShowing) == 0)
            {
                HideOverlay();
                return;
            }
        }

        if (!NativeMethods.GetCursorPos(out var cursor))
        {
            HideOverlay();
            return;
        }

        var moved = !_cursorValid || cursor.X != _cursor.X || cursor.Y != _cursor.Y;
        _cursor = cursor;
        _cursorValid = true;
        if (moved)
        {
            _lastMovement = now;
        }
        UpdateTrail();
        var hasTrail = _trail.Count > 0;
        var lowLatencyTracking = snapshot.Configuration.Settings.LowLatencyTracking &&
                                 _nativeTracking.IsAvailable && !hasTrail;
        var windowRefreshDue = !hasTrail && IsVisible &&
                               now - _lastWindowRefresh >= WindowRefreshInterval;
        var dpiChanged = false;
        if (!hasTrail && IsVisible)
        {
            if (windowRefreshDue || (moved && !lowLatencyTracking))
            {
                dpiChanged = MoveStaticOverlayWindow();
                _lastWindowRefresh = now;
            }
            else if (moved)
            {
                dpiChanged = HasDpiScaleChanged();
            }
        }
        var animated = _theme.HueCycleEnabled || _theme.PulseEnabled;
        var frameInterval = moved && hasTrail ? 8 : 16;
        var frameDue = now - _lastRender >= TimeSpan.FromMilliseconds(frameInterval);
        if (_renderInvalidated || dpiChanged || !IsVisible || (frameDue && (animated || hasTrail)))
        {
            RenderFrame();
            _lastRender = now;
            _renderInvalidated = false;
        }
        UpdateNativeTracking(lowLatencyTracking && IsVisible);
        SetTimerInterval(lowLatencyTracking
            ? 16
            : now - _lastMovement < TimeSpan.FromMilliseconds(250) ? 4 : 16);
    }

    private void SetTimerInterval(double milliseconds)
    {
        var interval = TimeSpan.FromMilliseconds(milliseconds);
        if (_timer.Interval != interval)
        {
            _timer.Interval = interval;
        }
    }

    private void RefreshProfile(OverlaySnapshot snapshot)
    {
        var foreground = snapshot.DesignerPreviewProfile is null || snapshot.DesignerPreviewTheme is null
            ? NativeMethods.GetForegroundApplication()
            : null;
        var selection = OverlaySelection.Resolve(snapshot, foreground);
        var profile = selection.Profile;
        var theme = selection.Theme;
        if (!ReferenceEquals(_profile, profile) || !ReferenceEquals(_theme, theme))
        {
            _renderInvalidated = true;
        }
        _profile = profile;
        _theme = theme;

        var profileName = profile?.Name;
        if (!string.Equals(profileName, _reportedProfile, StringComparison.Ordinal))
        {
            _reportedProfile = profileName;
            _activeProfileChanged(profileName);
        }
    }

    private void UpdateTrail()
    {
        if (_theme is null)
        {
            return;
        }

        var now = _clock.Elapsed;
        var duration = TimeSpan.FromMilliseconds(_theme.TrailDurationMs);
        _trail.RemoveAll(sample => now - sample.Time > duration);
        if (_theme.TrailLength <= 0 || _theme.TrailDurationMs <= 0)
        {
            _trail.Clear();
            return;
        }

        var moved = _trail.Count == 0 ||
                    Math.Abs(_trail[^1].X - _cursor.X) + Math.Abs(_trail[^1].Y - _cursor.Y) >= 2;
        if (moved)
        {
            _trail.Add(new TrailSample(_cursor.X, _cursor.Y, now));
        }
        while (_trail.Count > _theme.TrailLength)
        {
            _trail.RemoveAt(0);
        }
    }

    private void RenderFrame()
    {
        if (_handle == 0 || !_cursorValid || _theme is null || _profile is null)
        {
            return;
        }

        var padding = (int)Math.Ceiling(_theme.Size + _theme.GlowRadius + 12);
        var minX = _cursor.X;
        var minY = _cursor.Y;
        var maxX = _cursor.X;
        var maxY = _cursor.Y;
        foreach (var point in _trail)
        {
            minX = Math.Min(minX, point.X);
            minY = Math.Min(minY, point.Y);
            maxX = Math.Max(maxX, point.X);
            maxY = Math.Max(maxY, point.Y);
        }

        var left = minX - padding;
        var top = minY - padding;
        var width = Math.Max(2, maxX - minX + padding * 2);
        var height = Math.Max(2, maxY - minY + padding * 2);
        NativeMethods.SetWindowPos(_handle, NativeMethods.HwndTopmost, left, top, width, height,
            NativeMethods.SwpNoActivate | NativeMethods.SwpShowWindow);
        _lastWindowRefresh = _clock.Elapsed;

        var dpiScale = Math.Max(1, NativeMethods.GetDpiForWindow(_handle)) / 96d;
        _lastDpiScale = dpiScale;
        var now = _clock.Elapsed;
        var visualTrail = _trail.Select(sample => new VisualTrailPoint(
            new System.Windows.Point((sample.X - left) / dpiScale, (sample.Y - top) / dpiScale),
            Math.Clamp(1 - (now - sample.Time).TotalMilliseconds / Math.Max(1, _theme.TrailDurationMs), 0, 1)))
            .ToArray();
        _visual.SetState(
            _theme,
            _profile.DisplayMode,
            new System.Windows.Point((_cursor.X - left) / dpiScale, (_cursor.Y - top) / dpiScale),
            visualTrail,
            dpiScale,
            now);
        if (!IsVisible)
        {
            Show();
        }
    }

    private bool MoveStaticOverlayWindow()
    {
        if (_handle == 0 || _theme is null)
        {
            return false;
        }

        var padding = (int)Math.Ceiling(_theme.Size + _theme.GlowRadius + 12);
        NativeMethods.SetWindowPos(
            _handle,
            NativeMethods.HwndTopmost,
            _cursor.X - padding,
            _cursor.Y - padding,
            Math.Max(2, padding * 2),
            Math.Max(2, padding * 2),
            NativeMethods.SwpNoActivate | NativeMethods.SwpShowWindow);
        var dpiScale = Math.Max(1, NativeMethods.GetDpiForWindow(_handle)) / 96d;
        var changed = Math.Abs(dpiScale - _lastDpiScale) > 0.001;
        _lastDpiScale = dpiScale;
        return changed;
    }

    private bool HasDpiScaleChanged()
    {
        if (_handle == 0)
        {
            return false;
        }

        var dpiScale = Math.Max(1, NativeMethods.GetDpiForWindow(_handle)) / 96d;
        var changed = Math.Abs(dpiScale - _lastDpiScale) > 0.001;
        _lastDpiScale = dpiScale;
        return changed;
    }

    private void UpdateNativeTracking(bool enabled)
    {
        var padding = _theme is null
            ? 0
            : (int)Math.Ceiling(_theme.Size + _theme.GlowRadius + 12);
        _nativeTracking.Update(_handle, enabled, padding, padding);
    }

    private void HideOverlay()
    {
        UpdateNativeTracking(false);
        _trail.Clear();
        _cursorValid = false;
        _renderInvalidated = true;
        if (IsVisible)
        {
            Hide();
        }
    }

    private void ResetAfterIdle()
    {
        UpdateNativeTracking(false);
        _trail.Clear();
        _cursorValid = false;
        _lastForegroundCheck = null;
        _lastWindowRefresh = TimeSpan.Zero;
        _renderInvalidated = true;
        if (IsVisible)
        {
            Hide();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        UpdateNativeTracking(false);
        _nativeTracking.Dispose();
        base.OnClosed(e);
    }

    private sealed record TrailSample(int X, int Y, TimeSpan Time);
}
