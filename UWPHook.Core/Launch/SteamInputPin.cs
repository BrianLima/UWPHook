namespace UWPHook.Core.Launch;

/// <summary>
/// Keeps Steam Input on the game's own controller layout for one session, through
/// <see cref="ISteamInputLayout"/>. Steam starts the game's processes through Windows' activation manager, not as
/// children of UWPHook, so Steam never ties them to the shortcut: a few seconds in, when the game's own window
/// takes focus, Steam falls back to its Desktop layout, which is keyboard and mouse. Pinning the shortcut's own app
/// id keeps its controller layout in force for the whole session.
///
/// Undoing the pin matters more than making it: a forced layout is global and stays in force until it is reset or
/// Steam quits, so <see cref="Unpin"/> belongs in a <c>finally</c>, and a pin a killed run left behind is undone by
/// <see cref="UnpinAfterCrash"/> on the next start, whatever that start is for. Nothing here may throw, and nothing
/// here may fail a launch: the game starting matters more than its controller layout.
/// </summary>
/// <param name="enabled">
/// Settings → the game's controller layout. When it is off nothing is pinned or reset, but a pin from an earlier
/// run is still undone, so turning it off never strands one.
/// </param>
public sealed class SteamInputPin(ISteamInputLayout layout, IPinnedLayoutMarker marker, bool enabled)
{
    /// <summary>Told which app id was pinned. Core has no logger: the app logs here.</summary>
    public Action<uint> OnPinned { get; init; } = _ => { };

    public Action OnUnpinned { get; init; } = () => { };

    /// <summary>Told that a pin an earlier run left behind was undone.</summary>
    public Action OnUnpinnedAfterCrash { get; init; } = () => { };

    /// <summary>Told what Steam sent when it was not an app id. Nothing is pinned, and the launch goes on.</summary>
    public Action<string?> OnAppIdRefused { get; init; } = _ => { };

    /// <summary>Told which step failed, and why. A launch must never fail over its controller layout.</summary>
    public Action<string, Exception> OnFailed { get; init; } = (_, _) => { };

    private bool pinned;

    /// <summary>
    /// Pins Steam Input to the app id Steam passed in <c>SteamAppId</c>, for a launch Steam is streaming.
    /// Never throws.
    /// </summary>
    /// <param name="streaming">Whether Steam is streaming this launch; see <see cref="StreamedLaunch"/>.</param>
    public void Pin(string? steamAppId, bool streaming)
    {
        if (!enabled || !streaming) return;

        if (SteamInputAppId.From(steamAppId) is not { } appId)
        {
            OnAppIdRefused(steamAppId);
            return;
        }

        if (!Tried("pinning Steam Input to the game's controller layout", () => layout.PinTo(appId))) return;

        pinned = true;
        Tried("recording that Steam Input is pinned", marker.Write);
        OnPinned(appId);
    }

    /// <summary>Undoes this run's pin, if it made one. Never throws.</summary>
    public void Unpin()
    {
        if (!pinned) return;

        // The record stays when the reset failed, so the next start undoes the pin instead of leaving it.
        if (!Tried("resetting the forced Steam Input app id", layout.Unpin)) return;

        pinned = false;
        Forget();
        OnUnpinned();
    }

    /// <summary>
    /// Undoes a pin an earlier UWPHook left behind: it pinned a layout and was killed before it could reset it.
    /// Only UWPHook's own pin is undone, because a layout the user forced themselves leaves no record of ours.
    /// Never throws.
    /// </summary>
    public void UnpinAfterCrash()
    {
        if (!LeftPinned()) return;
        if (!Tried("resetting the forced Steam Input app id of an earlier run", layout.Unpin)) return;

        Forget();
        OnUnpinnedAfterCrash();
    }

    private bool LeftPinned()
    {
        try
        {
            return marker.Exists();
        }
        catch (Exception e)
        {
            OnFailed("looking for the record that Steam Input is pinned", e);
            return false;
        }
    }

    private void Forget() => Tried("removing the record that Steam Input is pinned", marker.Delete);

    private bool Tried(string what, Action step)
    {
        try
        {
            step();
            return true;
        }
        catch (Exception e)
        {
            OnFailed(what, e);
            return false;
        }
    }
}
