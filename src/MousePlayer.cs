using System.Diagnostics;
using System.Runtime.InteropServices;
using static MouseRecorder.NativeMethods;

namespace MouseRecorder;

/// <summary>Replays a <see cref="Recording"/> 1:1 with the original timing on a background thread.</summary>
internal static class MousePlayer
{
    private static readonly int InputSize = Marshal.SizeOf<INPUT>();

    /// <param name="repeats">Number of runs; 0 means endless until cancelled.</param>
    public static Task PlayAsync(Recording recording, int repeats, CancellationToken cancel)
    {
        return Task.Factory.StartNew(
            () => Run(recording, repeats, cancel),
            cancel,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
    }

    private static void Run(Recording recording, int repeats, CancellationToken cancel)
    {
        var pressed = new bool[5]; // L, R, M, X1, X2 currently held down by the replay
        timeBeginPeriod(1); // 1 ms timer resolution for accurate timing, only while playing
        try
        {
            for (int run = 0; repeats == 0 || run < repeats; run++)
            {
                if (cancel.IsCancellationRequested)
                {
                    return;
                }

                SetCursorPos(recording.StartX, recording.StartY);
                var clock = Stopwatch.StartNew();

                foreach (var e in recording.Events)
                {
                    if (!WaitUntil(clock, e.Ticks, cancel))
                    {
                        return;
                    }

                    Execute(e, pressed);
                }

                bool isLastRun = repeats != 0 && run == repeats - 1;
                if (!isLastRun && !WaitUntil(clock, recording.DurationTicks, cancel))
                {
                    return;
                }
            }
        }
        finally
        {
            // Never leave a mouse button stuck down, e.g. when stopped in the middle of a drag.
            ReleaseAll(pressed);
            timeEndPeriod(1);
        }
    }

    private static bool WaitUntil(Stopwatch clock, long targetTicks, CancellationToken cancel)
    {
        while (true)
        {
            if (cancel.IsCancellationRequested)
            {
                return false;
            }

            long remaining = targetTicks - clock.ElapsedTicks;
            if (remaining <= 0)
            {
                return true;
            }

            long remainingMs = remaining * 1000 / Stopwatch.Frequency;
            if (remainingMs > 2)
            {
                // Capped so a cancel request is noticed quickly even during long pauses.
                Thread.Sleep((int)Math.Min(remainingMs - 1, 50));
            }
            else
            {
                Thread.SpinWait(100);
            }
        }
    }

    private static void Execute(MouseEvent e, bool[] pressed)
    {
        SetCursorPos(e.X, e.Y);

        switch (e.Action)
        {
            case MouseAction.Move:
                break;
            case MouseAction.LeftDown: Button(pressed, 0, true, MOUSEEVENTF_LEFTDOWN, 0); break;
            case MouseAction.LeftUp: Button(pressed, 0, false, MOUSEEVENTF_LEFTUP, 0); break;
            case MouseAction.RightDown: Button(pressed, 1, true, MOUSEEVENTF_RIGHTDOWN, 0); break;
            case MouseAction.RightUp: Button(pressed, 1, false, MOUSEEVENTF_RIGHTUP, 0); break;
            case MouseAction.MiddleDown: Button(pressed, 2, true, MOUSEEVENTF_MIDDLEDOWN, 0); break;
            case MouseAction.MiddleUp: Button(pressed, 2, false, MOUSEEVENTF_MIDDLEUP, 0); break;
            case MouseAction.XDown:
                Button(pressed, 2 + e.Data, true, MOUSEEVENTF_XDOWN, e.Data == 1 ? XBUTTON1 : XBUTTON2);
                break;
            case MouseAction.XUp:
                Button(pressed, 2 + e.Data, false, MOUSEEVENTF_XUP, e.Data == 1 ? XBUTTON1 : XBUTTON2);
                break;
            case MouseAction.Wheel:
                Send(MOUSEEVENTF_WHEEL, unchecked((uint)e.Data));
                break;
            case MouseAction.HWheel:
                Send(MOUSEEVENTF_HWHEEL, unchecked((uint)e.Data));
                break;
        }
    }

    private static void Button(bool[] pressed, int index, bool down, uint flags, uint data)
    {
        Send(flags, data);
        pressed[index] = down;
    }

    private static void ReleaseAll(bool[] pressed)
    {
        uint[] upFlags = [MOUSEEVENTF_LEFTUP, MOUSEEVENTF_RIGHTUP, MOUSEEVENTF_MIDDLEUP, MOUSEEVENTF_XUP, MOUSEEVENTF_XUP];
        uint[] upData = [0, 0, 0, XBUTTON1, XBUTTON2];
        for (int i = 0; i < pressed.Length; i++)
        {
            if (pressed[i])
            {
                Send(upFlags[i], upData[i]);
                pressed[i] = false;
            }
        }
    }

    private static void Send(uint flags, uint data)
    {
        var input = new INPUT
        {
            type = INPUT_MOUSE,
            mi = new MOUSEINPUT { dwFlags = flags, mouseData = data },
        };
        SendInput(1, [input], InputSize);
    }
}
