namespace UWPHook.Core.Install;

/// <summary>
/// Which UWPHook.exe path Steam shortcuts should point at. A Velopack install (Setup.exe, or Velopack's
/// Portable.zip) looks like <c>&lt;root&gt;\current\UWPHook.exe</c> plus a launcher stub at <c>&lt;root&gt;\UWPHook.exe</c>.
/// Shortcuts deliberately target the exe inside <c>current\</c>, NOT the stub: the stub starts
/// <c>current\UWPHook.exe</c> and exits right away, so Steam would think the game stopped and lose
/// playtime and streaming tracking, which is UWPHook's whole purpose. Velopack replaces the contents of
/// <c>current\</c> on update but keeps the folder's path, so <c>current\UWPHook.exe</c> stays valid.
/// </summary>
public static class InstallLayout
{
    /// <summary>
    /// The UWPHook.exe path to store in Steam shortcuts. Today this is always <paramref name="processPath"/>
    /// itself: the Velopack <c>current\</c> exe (see the class remarks for why not the root stub), or a plain
    /// portable folder. It stays the single seam for this decision.
    /// </summary>
    public static string StableExePath(string processPath) => processPath;

    /// <summary>
    /// Where <paramref name="processPath"/> says UWPHook runs from, for the log and the diagnostics report: a
    /// Velopack install updates itself and carries its own stub, a loose folder does neither.
    /// </summary>
    /// <param name="processPath">The running exe's path; null or empty when Windows did not report one.</param>
    public static InstallKind KindOf(string? processPath)
    {
        // Not System.IO.Path: Core is tested on Linux, where a backslash is not a separator.
        var parts = (processPath ?? "").Split('\\', '/');
        if (parts.Length < 2) return InstallKind.Unknown;

        // <root>\current\UWPHook.exe: the folder the exe sits in is the part before its file name.
        return parts[^2].Equals(VelopackCurrentFolder, StringComparison.OrdinalIgnoreCase)
            ? InstallKind.Velopack
            : InstallKind.LooseFolder;
    }

    /// <summary>The folder a Velopack install runs the app from; its parent is the install's root.</summary>
    private const string VelopackCurrentFolder = "current";
}
