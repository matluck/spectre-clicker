using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using static MouseRecorder.NativeMethods;

namespace MouseRecorder;

/// <summary>
/// Records physical mouse movement, clicks and wheel input via a low-level mouse hook.
/// Keyboard input is never recorded. Must be used from the UI thread (the hook needs its message loop).
/// </summary>
internal sealed class MouseHookRecorder : IDisposable
{
    /// <summary>Safety cap on memory use (about 50 MB, i.e. more than 30 minutes at 1000 Hz).</summary>
    public const int MaxEvents = 2_000_000;

    private readonly LowLevelMouseProc _proc; // kept as a field so the GC never collects the callback
    private readonly Func<IntPtr> _ownWindow;
    private readonly Stopwatch _clock = new();
    private readonly bool[] _suppressedButtons = new bool[5]; // L, R, M, X1, X2
    private List<MouseEvent> _events = new();
    private IntPtr _hook;
    private POINT _start;
    private bool _limitReached;

    public MouseHookRecorder(Func<IntPtr> ownWindow)
    {
        _ownWindow = ownWindow;
        _proc = HookCallback;
    }

    /// <summary>Raised (on the UI thread) once when <see cref="MaxEvents"/> is reached.</summary>
    public event EventHandler? LimitReached;

    public bool IsRecording => _hook != IntPtr.Zero;

    public int EventCount => _events.Count;

    public TimeSpan Elapsed => _clock.Elapsed;

    public void Start()
    {
        if (IsRecording)
        {
            throw new InvalidOperationException("Recording already running.");
        }

        _events = new List<MouseEvent>(4096);
        Array.Clear(_suppressedButtons);
        _limitReached = false;
        GetCursorPos(out _start);
        _clock.Restart();

        _hook = SetWindowsHookExW(WH_MOUSE_LL, _proc, GetModuleHandleW(null), 0);
        if (_hook == IntPtr.Zero)
        {
            _clock.Stop();
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    public Recording Stop()
    {
        Unhook();
        _clock.Stop();
        var recording = new Recording(_start.X, _start.Y, _events, _clock.ElapsedTicks);
        _events = new List<MouseEvent>();
        return recording;
    }

    public void Dispose() => Unhook();

    private void Unhook()
    {
        if (_hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        // Keep this fast: Windows silently removes low-level hooks that take too long.
        if (nCode >= 0 && _hook != IntPtr.Zero && !_limitReached)
        {
            var data = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
            if ((data.flags & (LLMHF_INJECTED | LLMHF_LOWER_IL_INJECTED)) == 0)
            {
                Capture((int)wParam, data);
            }
        }

        return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
    }

    private void Capture(int message, MSLLHOOKSTRUCT data)
    {
        long ticks = _clock.ElapsedTicks;
        int x = data.pt.X;
        int y = data.pt.Y;
        short highWord = unchecked((short)(data.mouseData >> 16));

        switch (message)
        {
            case WM_MOUSEMOVE:
                Add(ticks, x, y, MouseAction.Move, 0);
                break;
            case WM_LBUTTONDOWN: Down(0, ticks, data.pt, MouseAction.LeftDown, 0); break;
            case WM_LBUTTONUP: Up(0, ticks, data.pt, MouseAction.LeftUp, 0); break;
            case WM_RBUTTONDOWN: Down(1, ticks, data.pt, MouseAction.RightDown, 0); break;
            case WM_RBUTTONUP: Up(1, ticks, data.pt, MouseAction.RightUp, 0); break;
            case WM_MBUTTONDOWN: Down(2, ticks, data.pt, MouseAction.MiddleDown, 0); break;
            case WM_MBUTTONUP: Up(2, ticks, data.pt, MouseAction.MiddleUp, 0); break;
            case WM_XBUTTONDOWN:
            case WM_XBUTTONUP:
                if (highWord is 1 or 2)
                {
                    int index = 2 + highWord; // 3 = X1, 4 = X2
                    if (message == WM_XBUTTONDOWN)
                    {
                        Down(index, ticks, data.pt, MouseAction.XDown, highWord);
                    }
                    else
                    {
                        Up(index, ticks, data.pt, MouseAction.XUp, highWord);
                    }
                }

                break;
            case WM_MOUSEWHEEL:
                if (!IsOverOwnWindow(data.pt))
                {
                    Add(ticks, x, y, MouseAction.Wheel, highWord);
                }

                break;
            case WM_MOUSEHWHEEL:
                if (!IsOverOwnWindow(data.pt))
                {
                    Add(ticks, x, y, MouseAction.HWheel, highWord);
                }

                break;
        }
    }

    // Clicks on this program's own window (e.g. the Stop button) are not part of the run.
    // The matching button-up is suppressed too, so the replay never contains half a click.
    private void Down(int button, long ticks, POINT pt, MouseAction action, int data)
    {
        if (IsOverOwnWindow(pt))
        {
            _suppressedButtons[button] = true;
            return;
        }

        _suppressedButtons[button] = false;
        Add(ticks, pt.X, pt.Y, action, data);
    }

    private void Up(int button, long ticks, POINT pt, MouseAction action, int data)
    {
        if (_suppressedButtons[button])
        {
            _suppressedButtons[button] = false;
            return;
        }

        Add(ticks, pt.X, pt.Y, action, data);
    }

    private bool IsOverOwnWindow(POINT pt)
    {
        IntPtr own = _ownWindow();
        if (own == IntPtr.Zero)
        {
            return false;
        }

        IntPtr hit = WindowFromPoint(pt);
        return hit != IntPtr.Zero && GetAncestor(hit, GA_ROOT) == own;
    }

    private void Add(long ticks, int x, int y, MouseAction action, int data)
    {
        if (_events.Count >= MaxEvents)
        {
            _limitReached = true;
            LimitReached?.Invoke(this, EventArgs.Empty);
            return;
        }

        _events.Add(new MouseEvent(ticks, x, y, action, data));
    }
}
