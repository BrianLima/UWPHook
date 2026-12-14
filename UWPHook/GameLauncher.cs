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

        /// <summary>Stream mode: how long to keep looking for the game's own window before recording that none came.</summary>
        private static readonly TimeSpan StreamSplashHoldCap = TimeSpan.FromSeconds(60);

        /// <summary>Stream mode: how often to look for a window of the game's package while the splash is up.</summary>
        private static readonly TimeSpan StreamWindowPoll = TimeSpan.FromMilliseconds(500);

        /// <summary>Runs the whole session. Never throws: errors are logged and shown in a message box.</summary>
        /// <param name="inputPin">
        /// Holds Steam Input on this game's controller layout while it runs. It is reset in the <c>finally</c>: a
        /// forced layout is global and stays in force until it is reset, so leaving one behind would pin the
        /// user's controller to this game's layout everywhere.
        /// </param>
        public static async Task RunAsync(LaunchRequest request, ISettingsService settingsService, SteamInputPin inputPin)
        {
            SplashHold? splash = null;
            try
            {
                var settings = settingsService.Current;
                var poll = PollInterval(settings);
                LaunchLog.Header();
                LaunchLog.Request(request, settings, poll);
                LaunchLog.SteamEnvironment();

                // Only a streamed launch needs the pin: at the PC the game reads the pad itself, and Steam Input
                // never comes between them. Steam's own environment says which this is, not the stream mode setting.
                var streamed = StreamedLaunch.Detected(Environment.GetEnvironmentVariable);
                LaunchLog.Streamed(streamed);
                inputPin.Pin(Environment.GetEnvironmentVariable(SteamInputAppId.Variable), streamed);

                // Stream mode keeps the splash for the whole session, not just until the game has a window.
                // Steam ends the stream as soon as the process it launched owns no window, even when it has
                // already re-targeted its capture to the game: the host's log shows "Removing window <splash>
                // for process <UWPHook>" and "Lost Video Stream" within a second, with the game's own window
                // being captured at the time. The splash is not Topmost, so the game covers it once it is up.
                splash = settings.StreamMode ? ShowStreamSplash() : null;

                var watcher = new PackageProcessWatcher(new WindowsPackageLocations(WindowsOsVersion.Capabilities))
                {
                    OnFirstSighting = LaunchLog.FirstProcess,
                    OnLastProcessGone = () => LaunchLog.PackageGone(LauncherGrace),
                };
                var session = new GameSession(new ComActivator(), watcher, TimeProvider.System)
                {
                    OnWatcherError = e => Log.Warning(e, "Looking for processes of {FamilyName} failed", request.PackageFamilyName),
                };

                using var sessionEnded = new CancellationTokenSource();
                var running = session.RunAsync(request, poll, LauncherGrace);
                var watchingForWindow = splash is null
                    ? Task.CompletedTask
                    : LogGameWindowAsync(request.PackageFamilyName, sessionEnded.Token);

                try
                {
                    LaunchLog.Finished(request, await running);
                }
                finally
                {
                    await sessionEnded.CancelAsync();
                    await watchingForWindow;
                }
            }
            catch (Exception e)
            {
                Log.Error(e, "Launching {Aumid} failed", request.Aumid);
                MessageBox.Show(e.Message, "UWPHook", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                inputPin.Unpin();
                splash?.Close();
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
        private static SplashHold ShowStreamSplash()
        {
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

            var splash = new FullScreenLauncher();
            splash.Show();
            LaunchLog.SplashShown();
            return new SplashHold(splash);
        }

        /// <summary>
        /// Records whether the game ever showed a window of its own, and how long that took. It closes nothing:
        /// a launch that streams keeps its splash either way, and this is the line that says whether Steam had
        /// the game's window to re-target to.
        /// </summary>
        private static async Task LogGameWindowAsync(string packageFamilyName, CancellationToken sessionEnded)
        {
            var windows = new PackageWindowProbe(new PackageProcessWatcher(new WindowsPackageLocations(WindowsOsVersion.Capabilities)));
            var waiter = new GameWindowWaiter(windows, TimeProvider.System)
            {
                OnProbeError = e => Log.Warning(e, "Looking for a window of {FamilyName} failed", packageFamilyName),
            };

            var startedAt = Stopwatch.GetTimestamp();
            var outcome = await waiter.WaitAsync(packageFamilyName, StreamWindowPoll, StreamSplashHoldCap, sessionEnded);
            LaunchLog.GameWindowSeen(outcome, packageFamilyName, Stopwatch.GetElapsedTime(startedAt));
        }

        /// <summary>
        /// The splash while it is up. It closes once, with the session, and the close can be asked for from a
        /// thread that is not the window's, so it goes through the dispatcher.
        /// </summary>
        private sealed class SplashHold(Window window)
        {
            private readonly long shownAt = Stopwatch.GetTimestamp();

            private int closed;

            public void Close()
            {
                if (Interlocked.Exchange(ref closed, 1) != 0) return;

                window.Dispatcher.InvokeAsync(window.Close);
                LaunchLog.SplashClosed(Stopwatch.GetElapsedTime(shownAt));
            }
        }
    }
}
