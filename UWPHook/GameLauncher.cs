using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Serilog;
using UWPHook.Core.Configuration;
using UWPHook.Core.Launch;
using UWPHook.Infrastructure;

namespace UWPHook
{
    /// <summary>
    /// What UWPHook does when Steam starts it with a launch request: start the game and stay alive,
    /// with no main window, until the game's package has no process left. Steam counts playtime and
    /// shows "Playing" for as long as this runs.
    /// </summary>
    internal static class GameLauncher
    {
        /// <summary>
        /// How long the game's package may have no process before the session ends. Covers launchers
        /// that exit before the game appears (Halo MCC, Forza Horizon 5, Fallout 76).
        /// </summary>
        public static readonly TimeSpan LauncherGrace = TimeSpan.FromSeconds(10);

        /// <summary>Stream mode: how long the splash stays up so Steam's stream catches up before the game starts.</summary>
        private static readonly TimeSpan StreamSplashDuration = TimeSpan.FromSeconds(10);

        /// <summary>Runs the whole session. Never throws: errors are logged and shown in a message box.</summary>
        public static async Task RunAsync(LaunchRequest request, ISettingsService settingsService)
        {
            try
            {
                var settings = settingsService.Current;
                var poll = PollInterval(settings);
                LaunchLog.Header();
                LaunchLog.Request(request, settings, poll);
                LaunchLog.SteamEnvironment();

                // The splash is closed before the game is activated, so it never sits above the game.
                if (settings.StreamMode) await ShowStreamSplashAsync();

                var watcher = new PackageProcessWatcher(new WindowsPackageLocations(WindowsOsVersion.Capabilities))
                {
                    OnFirstSighting = LaunchLog.FirstProcess,
                    OnLastProcessGone = () => LaunchLog.PackageGone(LauncherGrace),
                };
                var session = new GameSession(new ComActivator(), watcher, TimeProvider.System)
                {
                    OnWatcherError = e => Log.Warning(e, "Looking for processes of {FamilyName} failed", request.PackageFamilyName),
                };
                LaunchLog.Finished(request, await session.RunAsync(request, poll, LauncherGrace));
            }
            catch (Exception e)
            {
                Log.Error(e, "Launching {Aumid} failed", request.Aumid);
                MessageBox.Show(e.Message, "UWPHook", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>Shows a broken launch (Steam passed arguments, but no AUMID). Never throws.</summary>
        public static void ReportInvalidArguments(string[] args)
        {
            Log.Error("Invalid launch arguments => " + string.Join(" | ", args));
            MessageBox.Show("Invalid launch arguments", "UWPHook", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        /// <summary>
        /// Settings → "Seconds" is how often to check whether the game is still running.
        /// At least one second, so a 0 does not turn the check into a busy loop.
        /// </summary>
        private static TimeSpan PollInterval(AppSettings settings) => TimeSpan.FromSeconds(Math.Max(1, settings.Seconds));

        /// <summary>
        /// The splash is the only window a launch may open. It renders in software, set before any window
        /// exists, so it does not hold the GPU and block NVIDIA Advanced Optimus from switching the
        /// display to the dGPU when the game starts (#165).
        /// </summary>
        private static async Task ShowStreamSplashAsync()
        {
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

            var splash = new FullScreenLauncher();
            splash.Show();
            var shownAt = Stopwatch.GetTimestamp();
            LaunchLog.SplashShown();
            try
            {
                await Task.Delay(StreamSplashDuration);
            }
            finally
            {
                splash.Close();
                LaunchLog.SplashClosed(Stopwatch.GetElapsedTime(shownAt));
            }
        }
    }
}
