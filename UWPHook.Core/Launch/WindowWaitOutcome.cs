namespace UWPHook.Core.Launch;

/// <summary>Why a <see cref="GameWindowWaiter"/> stopped waiting.</summary>
public enum WindowWaitOutcome
{
    /// <summary>A process of the package owns a window: the game is on screen.</summary>
    GameWindowAppeared,

    /// <summary>The cap elapsed and no window of the package was ever seen.</summary>
    TimedOut,

    /// <summary>The caller stopped waiting: the session it belongs to ended before any window appeared.</summary>
    Cancelled,
}
