namespace UWPHook.Core.Launch;

/// <summary>Tells whether any process of an installed package owns a window right now.</summary>
public interface IPackageWindowProbe
{
    /// <summary>
    /// True when at least one process of the package family owns a top-level window that is really on screen:
    /// one a stream can capture, and not a host window the compositor keeps hidden.
    /// </summary>
    bool AnyWindow(string packageFamilyName);
}
