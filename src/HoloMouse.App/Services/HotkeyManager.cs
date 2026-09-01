using System.Windows.Interop;
using HoloMouse.Core;

namespace HoloMouse.App.Services;

public sealed class HotkeyManager : IDisposable
{
    private const int HotkeyId = 0x484D;
    private readonly nint _window;
    private readonly HwndSource _source;
    private bool _registered;

    public HotkeyManager(nint window)
    {
        _window = window;
        _source = HwndSource.FromHwnd(window) ?? throw new InvalidOperationException("Window source is unavailable.");
        _source.AddHook(WindowProc);
    }

    public event EventHandler? Pressed;

    public bool Register(HotkeyGesture gesture)
    {
        if (_registered)
        {
            NativeMethods.UnregisterHotKey(_window, HotkeyId);
            _registered = false;
        }

        _registered = NativeMethods.RegisterHotKey(_window, HotkeyId, gesture.Modifiers, (uint)gesture.VirtualKey);
        return _registered;
    }

    private nint WindowProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == NativeMethods.WmHotkey && wParam == HotkeyId)
        {
            handled = true;
            Pressed?.Invoke(this, EventArgs.Empty);
        }

        return 0;
    }

    public void Dispose()
    {
        if (_registered)
        {
            NativeMethods.UnregisterHotKey(_window, HotkeyId);
        }
        _source.RemoveHook(WindowProc);
    }
}
