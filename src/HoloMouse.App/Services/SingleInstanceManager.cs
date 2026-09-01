using System.Threading;

namespace HoloMouse.App.Services;

public sealed class SingleInstanceManager : IDisposable
{
    private readonly Mutex _mutex;
    private readonly EventWaitHandle _activationEvent;
    private readonly CancellationTokenSource _cancellation = new();
    private readonly Task? _watcher;

    public SingleInstanceManager(string name)
    {
        _mutex = new Mutex(initiallyOwned: true, $"Local\\{name}-Mutex", out var createdNew);
        IsPrimary = createdNew;
        _activationEvent = new EventWaitHandle(false, EventResetMode.AutoReset, $"Local\\{name}-Activate");
        if (IsPrimary)
        {
            _watcher = Task.Run(WatchAsync);
        }
    }

    public bool IsPrimary { get; }
    public event EventHandler? ActivationRequested;

    public void SignalPrimary() => _activationEvent.Set();

    private void WatchAsync()
    {
        var handles = new WaitHandle[] { _activationEvent, _cancellation.Token.WaitHandle };
        while (WaitHandle.WaitAny(handles) == 0)
        {
            ActivationRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Dispose()
    {
        _cancellation.Cancel();
        _activationEvent.Set();
        try { _watcher?.Wait(TimeSpan.FromSeconds(1)); } catch (AggregateException) { }
        _activationEvent.Dispose();
        if (IsPrimary)
        {
            try { _mutex.ReleaseMutex(); } catch (ApplicationException) { }
        }
        _mutex.Dispose();
        _cancellation.Dispose();
    }
}
