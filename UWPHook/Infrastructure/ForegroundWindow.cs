using System.Diagnostics;
using System.Runtime.InteropServices;
using Serilog;

namespace UWPHook.Infrastructure
{
    /// <summary>What came of bringing a game to the front. Steam in-home streaming needs the game in front.</summary>
    internal enum ForegroundResult
    {
        /// <summary>Windows put the window in front.</summary>
        Brought,

        /// <summary>The process has no main window yet; a UWP game usually shows its own a moment later.</summary>
        NoWindow,

        /// <summary>Windows refused, as it does for a process that does not own the foreground.</summary>
        Refused,

        /// <summary>The process could not be looked at: it had already exited, or Windows said no.</summary>
        Failed,
    }

    /// <summary>Best-effort: brings a process's main window to the front, restoring it if minimized.</summary>
    internal static class ForegroundWindow
    {
        private const int SwShowMaximized = 3;

        /// <summary>Never throws: the process may already have exited, or have no window yet.</summary>
        public static ForegroundResult TryBring(int processId)
        {
            try
            {
                using var process = Process.GetProcessById(processId);
                var window = process.MainWindowHandle;
                if (window == IntPtr.Zero) return ForegroundResult.NoWindow;

                if (IsIconic(window)) ShowWindowAsync(window, SwShowMaximized);
                return SetForegroundWindow(window) ? ForegroundResult.Brought : ForegroundResult.Refused;
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                Log.Debug("Could not bring process {ProcessId} to the foreground: {Message}", processId, e.Message);
                return ForegroundResult.Failed;
            }
        }

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);
    }
}
