using System.Text;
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

    /// <summary>Says where UWPHook's own answers stop and the log it quotes begins.</summary>
    public const string LogHeading = "--- application.log ---";

    // The report is read on Windows and pasted into GitHub, which both expect CRLF, wherever this runs.
    private const string NewLine = "\r\n";

    public static string Compose(AppEnvironment app, AppSettings settings, string log) =>
        new StringBuilder()
            .Append("UWPHook diagnostics").Append(NewLine)
            .Append($"Version: {app.Version}").Append(NewLine)
            .Append($"Windows: {app.WindowsBuild}").Append(NewLine)
            .Append($"Architecture: {app.ProcessArchitecture}").Append(NewLine)
            .Append($"Install: {app.Install}").Append(NewLine)
            .Append($"Settings: {settings}").Append(NewLine)
            .Append(NewLine)
            .Append(LogHeading).Append(NewLine)
            .Append(Tail(log))
            .ToString();

    /// <summary>
    /// The last <see cref="LogTailLimit"/> characters of <paramref name="log"/>, starting at a line boundary so
    /// the report never opens with half a line, and marked with <see cref="LeftOut"/> when anything was cut.
    /// </summary>
    public static string Tail(string log)
    {
        if (log.Length <= LogTailLimit) return log;

        var cut = log.Length - LogTailLimit;
        var lineBreak = log.IndexOf('\n', cut);
        return LeftOut + NewLine + (lineBreak >= 0 ? log[(lineBreak + 1)..] : log[cut..]);
    }
}
