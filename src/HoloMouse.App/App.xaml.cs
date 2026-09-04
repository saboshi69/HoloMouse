using System.Threading;
using System.Windows;
using HoloMouse.App.Services;
using Microsoft.Win32;

namespace HoloMouse.App;

public partial class App : System.Windows.Application
{
    private SingleInstanceManager? _singleInstance;
    private MainWindow? _window;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _singleInstance = new SingleInstanceManager("HoloMouse-0F730C17-7DB2-4629-93A4-1F0F4973D80B");
        if (!_singleInstance.IsPrimary)
        {
            _singleInstance.SignalPrimary();
            Shutdown();
            return;
        }

        _singleInstance.ActivationRequested += (_, _) => Dispatcher.BeginInvoke(ShowMainWindow);
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;

        _window = new MainWindow();
        MainWindow = _window;
        _window.ExitRequested += (_, _) => Shutdown();

        var startMinimized = e.Args.Any(x => string.Equals(x, "--minimized", StringComparison.OrdinalIgnoreCase));
        if (!startMinimized)
        {
            _window.Show();
        }
    }

    private void ShowMainWindow()
    {
        if (_window is null)
        {
            return;
        }

        _window.Show();
        _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        _window?.SetSessionLocked(e.Reason == SessionSwitchReason.SessionLock);
        if (e.Reason == SessionSwitchReason.SessionUnlock)
        {
            _window?.RecoverAfterIdle();
        }
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume)
        {
            _window?.RecoverAfterIdle();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        _window?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}
