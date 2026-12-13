using UWPHook.Core.Configuration;
using UWPHook.Core.Diagnostics;

namespace UWPHook.Presentation;

/// <summary>What Settings needs from the running app beyond the settings themselves.</summary>
public interface IAppHost
{
    /// <summary>Which UWPHook is running, on which Windows: the window's title and the diagnostics report.</summary>
    AppEnvironment Environment { get; }

    /// <summary>Opens the link in the user's browser.</summary>
    void OpenUrl(string url);

    /// <summary>Makes the log write from <paramref name="level"/> on.</summary>
    void ApplyLogLevel(AppLogLevel level);

    /// <summary>Opens the folder that holds application.log, so the user can attach it to a bug report.</summary>
    void OpenLogFolder();

    /// <summary>The end of application.log, at most <see cref="DiagnosticsReport.LogTailLimit"/> characters; empty when it cannot be read.</summary>
    string ReadLogTail();

    /// <summary>Puts <paramref name="text"/> on the clipboard.</summary>
    void CopyToClipboard(string text);
}
