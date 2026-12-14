namespace UWPHook.Core.Launch;

/// <summary>
/// Waits until the game owns a window of its own. Steam binds its capture to the first window the process it
/// launched shows, and re-targets when the game shows its own, so a launch that streams has to keep a window up
/// until then: with none, Steam has no surface left to capture and takes the video stream to NONE.
/// </summary>
public sealed class GameWindowWaiter(IPackageWindowProbe probe, TimeProvider time)
{
    /// <summary>
    /// Told about each exception from the probe. A failed look counts as "no window yet", so a transient error
    /// neither ends the wait nor fails the launch. Core has no logger: the app logs here.
    /// </summary>
    public Action<Exception> OnProbeError { get; init; } = _ => { };

    /// <summary>
    /// Waits until a process of <paramref name="packageFamilyName"/> owns a window, or <paramref name="cap"/> has
    /// elapsed, whichever comes first.
    /// </summary>
    /// <param name="poll">How often to look for a window of the package.</param>
    /// <param name="cap">How long to wait at most, counted from the first look.</param>
    /// <param name="ct">Stops the wait: the session the splash belongs to has ended, so nothing is left to wait for.</param>
    public async Task<WindowWaitOutcome> WaitAsync(
        string packageFamilyName, TimeSpan poll, TimeSpan cap, CancellationToken ct = default)
    {
        if (ct.IsCancellationRequested) return WindowWaitOutcome.Cancelled;

        var startedAt = time.GetTimestamp();

        while (true)
        {
            if (Look(packageFamilyName)) return WindowWaitOutcome.GameWindowAppeared;
            if (time.GetElapsedTime(startedAt) >= cap) return WindowWaitOutcome.TimedOut;

            try
            {
                await Task.Delay(poll, time, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return WindowWaitOutcome.Cancelled;
            }
        }
    }

    private bool Look(string packageFamilyName)
    {
        try
        {
            return probe.AnyWindow(packageFamilyName);
        }
        catch (Exception e)
        {
            OnProbeError(e);
            return false; // a bad look is "no window yet": a launch must not fail over one
        }
    }
}
