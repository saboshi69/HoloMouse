using System.Diagnostics;
using HoloMouse.App.Services;

namespace HoloMouse.App.Overlay;

/// <summary>
/// Moves an already-rendered, click-through overlay window at up to 240 Hz.
/// This loop only reads the public Windows cursor position and repositions our
/// own window. It never hooks, injects, simulates input, or opens game memory.
/// </summary>
internal sealed class NativeCursorTrackingLoop : IDisposable
{
    private const long ActiveIntervalTicks = TimeSpan.TicksPerSecond / 240;
    private const long InactiveIntervalTicks = TimeSpan.TicksPerMillisecond * 50;
    private static readonly TimeSpan HeartbeatTimeout = TimeSpan.FromSeconds(2);
    private readonly object _gate = new();
    private readonly ManualResetEventSlim _ready = new(false);
    private readonly Thread _thread;
    private TrackingState _state;
    private long _lastHeartbeat;
    private volatile bool _available;
    private volatile bool _stopping;
    private bool _disposed;

    public NativeCursorTrackingLoop()
    {
        _thread = new Thread(ThreadMain)
        {
            Name = "HoloMouse low-latency cursor tracking",
            IsBackground = true,
            Priority = ThreadPriority.AboveNormal
        };
        _thread.Start();
        _ready.Wait(TimeSpan.FromSeconds(1));
    }

    public bool IsAvailable
    {
        get
        {
            var heartbeat = Volatile.Read(ref _lastHeartbeat);
            return _available && !_disposed && heartbeat != 0 &&
                   Stopwatch.GetElapsedTime(heartbeat) <= HeartbeatTimeout;
        }
    }

    public void Update(nint window, bool enabled, int anchorX, int anchorY)
    {
        lock (_gate)
        {
            _state = new TrackingState(window, enabled, anchorX, anchorY);
        }
    }

    private void ThreadMain()
    {
        try
        {
            RunTrackingLoop();
        }
        catch (Exception exception)
        {
            // Fail closed: the existing WPF tracking path remains active.
            Debug.WriteLine($"HoloMouse low-latency tracking stopped: {exception}");
        }
        finally
        {
            _available = false;
            _ready.Set();
        }
    }

    private void RunTrackingLoop()
    {
        var timer = NativeMethods.CreateWaitableTimerEx(
            0,
            null,
            NativeMethods.CreateWaitableTimerHighResolution,
            NativeMethods.TimerModifyState | NativeMethods.Synchronize);
        if (timer == 0)
        {
            timer = NativeMethods.CreateWaitableTimerEx(
                0,
                null,
                0,
                NativeMethods.TimerModifyState | NativeMethods.Synchronize);
        }

        if (timer == 0)
        {
            return;
        }

        _available = true;
        Volatile.Write(ref _lastHeartbeat, Stopwatch.GetTimestamp());
        _ready.Set();
        try
        {
            var cursorValid = false;
            var lastCursor = new NativeMethods.Point();
            var lastState = default(TrackingState);
            while (!_stopping)
            {
                TrackingState state;
                lock (_gate)
                {
                    state = _state;
                }

                var interval = state.Enabled ? ActiveIntervalTicks : InactiveIntervalTicks;
                if (!WaitForNextTick(timer, interval))
                {
                    return;
                }
                Volatile.Write(ref _lastHeartbeat, Stopwatch.GetTimestamp());
                lock (_gate)
                {
                    state = _state;
                }

                if (_stopping || !state.Enabled || state.Window == 0)
                {
                    cursorValid = false;
                    lastState = state;
                    continue;
                }

                if (!NativeMethods.GetCursorPos(out var cursor))
                {
                    continue;
                }

                var stateChanged = state != lastState;
                if (cursorValid && !stateChanged && cursor.X == lastCursor.X && cursor.Y == lastCursor.Y)
                {
                    continue;
                }

                if (!NativeMethods.SetWindowPos(
                    state.Window,
                    0,
                    cursor.X - state.AnchorX,
                    cursor.Y - state.AnchorY,
                    0,
                    0,
                    NativeMethods.SwpNoActivate |
                    NativeMethods.SwpNoSize |
                    NativeMethods.SwpNoZOrder |
                    NativeMethods.SwpNoOwnerZOrder |
                    NativeMethods.SwpNoSendChanging))
                {
                    return;
                }
                lastCursor = cursor;
                cursorValid = true;
                lastState = state;
            }
        }
        finally
        {
            NativeMethods.CancelWaitableTimer(timer);
            NativeMethods.CloseHandle(timer);
        }
    }

    private static bool WaitForNextTick(nint timer, long intervalTicks)
    {
        var dueTime = -intervalTicks;
        if (!NativeMethods.SetWaitableTimerEx(timer, ref dueTime, 0, 0, 0, 0, 0))
        {
            Thread.Sleep(TimeSpan.FromTicks(intervalTicks));
            return true;
        }

        var timeout = (uint)Math.Ceiling(TimeSpan.FromTicks(intervalTicks).TotalMilliseconds) + 100;
        return NativeMethods.WaitForSingleObject(timer, timeout) != uint.MaxValue;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _stopping = true;
        if (_thread.Join(TimeSpan.FromSeconds(1)))
        {
            _ready.Dispose();
        }
    }

    private readonly record struct TrackingState(nint Window, bool Enabled, int AnchorX, int AnchorY);
}
