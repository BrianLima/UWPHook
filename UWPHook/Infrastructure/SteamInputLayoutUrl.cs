using System.Diagnostics;
using UWPHook.Core.Launch;

namespace UWPHook.Infrastructure
{
    /// <summary>
    /// Steam's forced controller layout, asked for through the <c>steam://forceinputappid</c> URL the Steam client
    /// registers. It goes through the shell, so Steam handles it wherever it is installed, and it needs no answer:
    /// Steam keeps the layout until it is reset or Steam quits.
    /// </summary>
    internal sealed class SteamInputLayoutUrl : ISteamInputLayout
    {
        /// <summary>The app id that gives Steam Input the choice of layout back.</summary>
        private const uint NoApp = 0;

        public void PinTo(uint appId) => Open(appId);

        public void Unpin() => Open(NoApp);

        private static void Open(uint appId) =>
            Process.Start(new ProcessStartInfo { FileName = $"steam://forceinputappid/{appId}", UseShellExecute = true });
    }
}
