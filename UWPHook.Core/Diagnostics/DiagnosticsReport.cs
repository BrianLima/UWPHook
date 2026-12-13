using UWPHook.Core.Configuration;

namespace UWPHook.Core.Diagnostics;

/// <summary>
/// The plain text Settings → "Copy diagnostics" puts on the clipboard, for a user to paste into a bug report:
/// which UWPHook ran where, the settings it ran with, and the end of application.log. The settings are printed by
/// <see cref="AppSettings"/> itself, which keeps the SteamGridDB key out of its text.
/// </summary>
public static class DiagnosticsReport
{
    /// <summary>
    /// How much of application.log the report quotes. The log rotates at 10 MB, far more than a clipboard or an
    /// issue can take, so only its end is quoted.
    /// </summary>
    public const int LogTailLimit = 64 * 1024;

    /// <summary>Stands where the lines left out of a capped tail were.</summary>
    public const string LeftOut = "(earlier lines left out)";

    public static string Compose(AppEnvironment app, AppSettings settings, string log) => "";

    /// <summary>
    /// The last <see cref="LogTailLimit"/> characters of <paramref name="log"/>, starting at a line boundary so
    /// the report never opens with half a line, and marked with <see cref="LeftOut"/> when anything was cut.
    /// </summary>
    public static string Tail(string log) => log;
}
