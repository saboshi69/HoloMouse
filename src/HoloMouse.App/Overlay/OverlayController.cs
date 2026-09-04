using System.Windows.Threading;
using HoloMouse.Core;

namespace HoloMouse.App.Overlay;

public sealed class OverlayController : IDisposable
{
    private readonly object _gate = new();
    private readonly Thread _thread;
    private readonly ManualResetEventSlim _ready = new(false);
    private Dispatcher? _dispatcher;
    private AppConfiguration _configuration;
    private CursorProfile? _designerPreviewProfile;
    private CursorTheme? _designerPreviewTheme;
    private bool _paused;
    private bool _sessionLocked;
    private long _recoveryVersion;
    private bool _disposed;

    public OverlayController(AppConfiguration configuration)
    {
        _configuration = configuration;
        _thread = new Thread(ThreadMain)
        {
            Name = "HoloMouse passive overlay",
            IsBackground = true
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        _ready.Wait(TimeSpan.FromSeconds(5));
    }

    public event EventHandler<string?>? ActiveProfileChanged;

    public bool IsPaused
    {
        get { lock (_gate) return _paused; }
    }

    public void UpdateConfiguration(AppConfiguration configuration)
    {
        lock (_gate)
        {
            _configuration = configuration;
        }
    }

    public void SetDesignerPreview(CursorTheme? theme, CursorDisplayMode mode)
    {
        lock (_gate)
        {
            if (theme is null)
            {
                _designerPreviewProfile = null;
                _designerPreviewTheme = null;
                return;
            }

            _designerPreviewTheme = theme.Clone();
            _designerPreviewProfile = new CursorProfile
            {
                Id = Guid.Empty,
                Name = "Designer preview",
                DisplayMode = mode,
                ThemeId = _designerPreviewTheme.Id
            };
        }
    }

    public void TogglePaused()
    {
        lock (_gate)
        {
            _paused = !_paused;
        }
    }

    public void SetSessionLocked(bool value)
    {
        lock (_gate)
        {
            _sessionLocked = value;
        }
    }

    public void RecoverAfterIdle()
    {
        lock (_gate)
        {
            _recoveryVersion++;
        }
    }

    private OverlaySnapshot GetSnapshot()
    {
        lock (_gate)
        {
            return new OverlaySnapshot(
                _configuration,
                _paused,
                _sessionLocked,
                _designerPreviewProfile,
                _designerPreviewTheme,
                _recoveryVersion);
        }
    }

    private void ThreadMain()
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
        var window = new CursorOverlayWindow(GetSnapshot, profile =>
            ActiveProfileChanged?.Invoke(this, profile));
        window.Show();
        window.Hide();
        _ready.Set();
        Dispatcher.Run();
        window.Close();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _dispatcher?.BeginInvokeShutdown(DispatcherPriority.Send);
        _thread.Join(TimeSpan.FromSeconds(2));
        _ready.Dispose();
    }
}

internal sealed record OverlaySnapshot(
    AppConfiguration Configuration,
    bool Paused,
    bool SessionLocked,
    CursorProfile? DesignerPreviewProfile,
    CursorTheme? DesignerPreviewTheme,
    long RecoveryVersion = 0);
