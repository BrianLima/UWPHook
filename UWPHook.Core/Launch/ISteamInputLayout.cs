namespace UWPHook.Core.Launch;

/// <summary>
/// The controller layout Steam Input forces, which Steam takes from <c>steam://forceinputappid</c>: it pins Steam
/// Input to one app's controller configuration instead of letting it fall back to the Desktop layout. A forced
/// layout stays in force until it is reset or Steam quits.
/// </summary>
public interface ISteamInputLayout
{
    /// <summary>Pins Steam Input to the controller layout of <paramref name="appId"/>.</summary>
    void PinTo(uint appId);

    /// <summary>Lets Steam Input choose the layout again.</summary>
    void Unpin();
}
