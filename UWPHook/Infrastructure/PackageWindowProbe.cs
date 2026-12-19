using System.Runtime.InteropServices;
using UWPHook.Core.Launch;

namespace UWPHook.Infrastructure
{
    /// <summary>
    /// Whether a package's processes have a window on screen, asking
    /// <see cref="PackageProcessWatcher"/> which processes those are. Make one per game session and use it from
    /// one thread at a time, like the watcher it asks.
    /// </summary>
    internal sealed class PackageWindowProbe(PackageProcessWatcher processes) : IPackageWindowProbe
    {
        /// <summary>DWMWA_CLOAKED: non-zero when the compositor does not draw the window, however visible it is.</summary>
        private const int DwmwaCloaked = 14;

        private const int SOk = 0;

        public bool AnyWindow(string packageFamilyName)
        {
            var processIds = processes.ProcessIdsOf(packageFamilyName);
            return processIds.Count > 0 && AnyVisibleWindow(processIds);
        }

        /// <summary>
        /// Whether any top-level window of these processes is on screen. Internal so a test can ask it about a real
        /// window, which no fake package can provide.
        /// </summary>
        internal static bool AnyVisibleWindow(HashSet<int> processIds)
        {
            var found = false;
            EnumWindows((window, _) =>
            {
                if (!OwnedByAny(window, processIds) || !IsOnScreen(window)) return true; // keep looking

                found = true;
                return false;
            }, IntPtr.Zero);

            return found;
        }

        private static bool OwnedByAny(IntPtr window, HashSet<int> processIds)
        {
            GetWindowThreadProcessId(window, out var processId);
            return processIds.Contains(processId);
        }

        /// <summary>
        /// A packaged app owns host windows (<c>ApplicationFrameWindow</c>) that Windows keeps cloaked, and a
        /// cloaked window has nothing on screen for a stream to capture, so only a drawn one counts.
        /// </summary>
        private static bool IsOnScreen(IntPtr window) =>
            IsWindowVisible(window) && !IsCloaked(window) && HasSize(window);

        /// <summary>Windows that have no cloaking (before Windows 8) answer with a failure HRESULT: not cloaked.</summary>
        private static bool IsCloaked(IntPtr window) =>
            DwmGetWindowAttribute(window, DwmwaCloaked, out var cloaked, sizeof(int)) == SOk && cloaked != 0;

        /// <summary>A window with no area draws nothing. The four values are a RECT: left, top, right, bottom.</summary>
        private static bool HasSize(IntPtr window)
        {
            var bounds = new int[4];
            return GetWindowRect(window, bounds) && bounds[2] > bounds[0] && bounds[3] > bounds[1];
        }

        private delegate bool EnumWindowsCallback(IntPtr window, IntPtr parameter);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsCallback callback, IntPtr parameter);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out int processId);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr window, [Out] int[] bounds);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);
    }
}
