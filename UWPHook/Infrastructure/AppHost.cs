using System.Diagnostics;
using System.Windows;
using UWPHook.Core.Configuration;
using UWPHook.Core.Diagnostics;
using UWPHook.Presentation;

namespace UWPHook.Infrastructure
{
    /// <summary>The running app as Settings sees it: what it is, the browser, the log level and the log itself.</summary>
    internal sealed class AppHost : IAppHost
    {
        public AppEnvironment Environment => WindowsAppEnvironment.Current;

        public void OpenUrl(string url) => Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });

        public void ApplyLogLevel(AppLogLevel level) => AppLog.ApplyLevel(level);

        public void OpenLogFolder() => Process.Start(new ProcessStartInfo { FileName = AppLog.Folder, UseShellExecute = true });

        public string ReadLogTail() => LogFile.Tail(AppLog.FilePath, DiagnosticsReport.LogTailLimit);

        public void CopyToClipboard(string text) => Clipboard.SetText(text);
    }
}
