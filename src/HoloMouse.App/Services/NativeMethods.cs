using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace HoloMouse.App.Services;

internal static class NativeMethods
{
    internal const int GwlExStyle = -20;
    internal const long WsExTransparent = 0x00000020L;
    internal const long WsExToolWindow = 0x00000080L;
    internal const long WsExNoActivate = 0x08000000L;
    internal const int WmMouseActivate = 0x0021;
    internal const int WmNchittest = 0x0084;
    internal const int HtTransparent = -1;
    internal const int MaNoActivate = 3;
    internal const int WmHotkey = 0x0312;
    internal const uint SwpNoActivate = 0x0010;
    internal const uint SwpNoSize = 0x0001;
    internal const uint SwpNoZOrder = 0x0004;
    internal const uint SwpNoOwnerZOrder = 0x0200;
    internal const uint SwpNoSendChanging = 0x0400;
    internal const uint SwpShowWindow = 0x0040;
    internal const uint ProcessQueryLimitedInformation = 0x1000;
    internal const int CursorShowing = 0x00000001;
    internal const uint CreateWaitableTimerHighResolution = 0x00000002;
    internal const uint TimerModifyState = 0x0002;
    internal const uint Synchronize = 0x00100000;
    internal static readonly nint HwndTopmost = new(-1);

    [StructLayout(LayoutKind.Sequential)]
    internal struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct CursorInfo
    {
        public int CbSize;
        public int Flags;
        public nint HCursor;
        public Point ScreenPos;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetCursorPos(out Point point);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetCursorInfo(ref CursorInfo info);

    [DllImport("user32.dll")]
    internal static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    internal static extern uint GetWindowThreadProcessId(nint window, out uint processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool IsIconic(nint window);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern nint OpenProcess(uint desiredAccess, bool inheritHandle, uint processId);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool QueryFullProcessImageName(nint process, int flags, StringBuilder path, ref int size);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool CloseHandle(nint handle);

    [DllImport("kernel32.dll", EntryPoint = "CreateWaitableTimerExW", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern nint CreateWaitableTimerEx(
        nint timerAttributes,
        string? timerName,
        uint flags,
        uint desiredAccess);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetWaitableTimerEx(
        nint timer,
        ref long dueTime,
        int period,
        nint completionRoutine,
        nint completionArgument,
        nint wakeContext,
        uint tolerableDelay);

    [DllImport("kernel32.dll")]
    internal static extern uint WaitForSingleObject(nint handle, uint milliseconds);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool CancelWaitableTimer(nint timer);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    internal static extern nint GetWindowLongPtr(nint window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    internal static extern nint SetWindowLongPtr(nint window, int index, nint newLong);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetWindowPos(
        nint window, nint insertAfter, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll")]
    internal static extern uint GetDpiForWindow(nint window);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool UnregisterHotKey(nint window, int id);

    internal static ForegroundApplication? GetForegroundApplication()
    {
        var window = GetForegroundWindow();
        if (window == 0 || IsIconic(window))
        {
            return null;
        }

        GetWindowThreadProcessId(window, out var processId);
        if (processId == 0)
        {
            return null;
        }

        string? path = null;
        var process = OpenProcess(ProcessQueryLimitedInformation, false, processId);
        if (process != 0)
        {
            try
            {
                var buffer = new StringBuilder(1024);
                var length = buffer.Capacity;
                if (QueryFullProcessImageName(process, 0, buffer, ref length))
                {
                    path = buffer.ToString();
                }
            }
            finally
            {
                CloseHandle(process);
            }
        }

        var name = path is null ? TryGetProcessName(processId) : Path.GetFileName(path);
        return string.IsNullOrWhiteSpace(name) ? null : new ForegroundApplication(name, path, window);
    }

    private static string? TryGetProcessName(uint processId)
    {
        try
        {
            return System.Diagnostics.Process.GetProcessById((int)processId).ProcessName + ".exe";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return null;
        }
    }
}

internal sealed record ForegroundApplication(string ExecutableName, string? FullPath, nint Window);
