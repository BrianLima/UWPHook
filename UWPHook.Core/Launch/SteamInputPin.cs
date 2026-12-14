namespace UWPHook.Core.Launch;

/// <summary>
/// Keeps Steam Input on the game's own controller layout for one session.
/// </summary>
public sealed class SteamInputPin
{
    public SteamInputPin(ISteamInputLayout layout, IPinnedLayoutMarker marker, bool enabled) =>
        throw new NotImplementedException();

    /// <summary>Told which app id was pinned. Core has no logger: the app logs here.</summary>
    public Action<uint> OnPinned { get; init; } = _ => { };

    public Action OnUnpinned { get; init; } = () => { };

    /// <summary>Told that a pin an earlier run left behind was undone.</summary>
    public Action OnUnpinnedAfterCrash { get; init; } = () => { };

    /// <summary>Told what Steam sent when it was not an app id. Nothing is pinned, and the launch goes on.</summary>
    public Action<string?> OnAppIdRefused { get; init; } = _ => { };

    /// <summary>Told which step failed, and why. A launch must never fail over its controller layout.</summary>
    public Action<string, Exception> OnFailed { get; init; } = (_, _) => { };

    /// <summary>Pins Steam Input to the app id Steam passed in <c>SteamAppId</c>. Never throws.</summary>
    public void Pin(string? steamAppId) => throw new NotImplementedException();

    /// <summary>Undoes this run's pin, if it made one. Never throws.</summary>
    public void Unpin() => throw new NotImplementedException();

    /// <summary>Undoes a pin an earlier UWPHook left behind. Never throws.</summary>
    public void UnpinAfterCrash() => throw new NotImplementedException();
}
