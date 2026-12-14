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

        /// <summary>
        /// Stream mode: how long the splash may stay up waiting for the game's own window. Past it the splash
        /// closes anyway, so a game that never shows a window does not hold it up for the whole session.
        /// </summary>
        private static readonly TimeSpan StreamSplashHoldCap = TimeSpan.FromSeconds(60);

        /// <summary>Stream mode: how often to look for a window of the game's package while the splash is up.</summary>
        private static readonly TimeSpan StreamWindowPoll = TimeSpan.FromMilliseconds(500);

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

                // The splash is held across the activation and until the game owns a window: Steam binds its
                // capture to the first window this process shows, so a splash closed before the game has one of
                // its own leaves Steam with no surface to capture and the stream dies. It is not Topmost, so the
                // game is in front of it from the moment it takes the foreground.
                var splash = settings.StreamMode ? ShowStreamSplash() : null;

                var watcher = new PackageProcessWatcher(new WindowsPackageLocations(WindowsOsVersion.Capabilities))
                {
                    OnFirstSighting = LaunchLog.FirstProcess,
                    OnLastProcessGone = () => LaunchLog.PackageGone(LauncherGrace),
                };
                var session = new GameSession(new ComActivator(), watcher, TimeProvider.System)
                {
                    OnWatcherError = e => Log.Warning(e, "Looking for processes of {FamilyName} failed", request.PackageFamilyName),
                };

                var running = session.RunAsync(request, poll, LauncherGrace);

                if (splash is not null)
                {
                    // A session that ends before any window appears (the game failed to start, or exited at once)
                    // takes the splash with it, instead of leaving it up for the rest of the cap.
                    using var sessionEnded = new CancellationTokenSource();
                    var holding = HoldSplashAsync(splash, request.PackageFamilyName, sessionEnded.Token);
                    if (await Task.WhenAny(holding, running) == running) await sessionEnded.CancelAsync();
                    await holding;
                }

                LaunchLog.Finished(request, await running);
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
        private static SplashHold ShowStreamSplash()
        {
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

            var splash = new FullScreenLauncher();
            splash.Show();
            LaunchLog.SplashShown();
            return new SplashHold(splash);
        }

        /// <summary>Keeps the splash up until the game owns a window, the cap elapses, or the session ends.</summary>
        private static async Task HoldSplashAsync(SplashHold splash, string packageFamilyName, CancellationToken sessionEnded)
        {
            var windows = new PackageWindowProbe(new PackageProcessWatcher(new WindowsPackageLocations(WindowsOsVersion.Capabilities)));
            var waiter = new GameWindowWaiter(windows, TimeProvider.System)
            {
                OnProbeError = e => Log.Warning(e, "Looking for a window of {FamilyName} failed", packageFamilyName),
            };

            splash.Close(
                await waiter.WaitAsync(packageFamilyName, StreamWindowPoll, StreamSplashHoldCap, sessionEnded),
                packageFamilyName);
        }

        /// <summary>
        /// The splash while it is up. Both reasons to close it can arrive at once, and the wait that finds them
        /// does not run on the window's thread, so closing happens once and through the dispatcher.
        /// </summary>
        private sealed class SplashHold(Window window)
        {
            private readonly long shownAt = Stopwatch.GetTimestamp();

            private int closed;

            public void Close(WindowWaitOutcome reason, string packageFamilyName)
            {
                if (Interlocked.Exchange(ref closed, 1) != 0) return;

                window.Dispatcher.InvokeAsync(window.Close);
                LaunchLog.SplashClosed(reason, packageFamilyName, Stopwatch.GetElapsedTime(shownAt));
            }
        }
    }
}
