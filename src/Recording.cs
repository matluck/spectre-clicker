namespace MouseRecorder;

internal enum MouseAction : byte
{
    Move,
    LeftDown,
    LeftUp,
    RightDown,
    RightUp,
    MiddleDown,
    MiddleUp,
    XDown,
    XUp,
    Wheel,
    HWheel,
}

/// <param name="Ticks">Stopwatch ticks since the start of the recording.</param>
/// <param name="Data">Wheel delta, or the X button number (1 or 2).</param>
internal readonly record struct MouseEvent(long Ticks, int X, int Y, MouseAction Action, int Data);

/// <summary>A single recorded run. Kept in memory only; never written to disk.</summary>
internal sealed class Recording
{
    public Recording(int startX, int startY, IReadOnlyList<MouseEvent> events, long durationTicks)
    {
        StartX = startX;
        StartY = startY;
        Events = events;
        DurationTicks = durationTicks;
    }

    public int StartX { get; }
    public int StartY { get; }
    public IReadOnlyList<MouseEvent> Events { get; }
    public long DurationTicks { get; }

    public int ClickCount => Events.Count(e => e.Action is MouseAction.LeftDown or MouseAction.RightDown
        or MouseAction.MiddleDown or MouseAction.XDown);
}
