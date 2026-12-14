using System.Collections;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Serilog;
using UWPHook.Core.Configuration;
using UWPHook.Core.Diagnostics;
using UWPHook.Core.Launch;

namespace UWPHook.Infrastructure
{
    /// <summary>
    /// The trail one launch leaves in application.log. A launch opens no window and has nobody watching it, so the
    /// log is the only account of what happened; it is written at Information, which
    /// <see cref="EffectiveLogLevel"/> guarantees a launch. Static state is honest here: one launch is one game in
    /// one process. No line may throw, and none may wait.
    /// </summary>
    internal static class LaunchLog
    {
        private static readonly Stopwatch Session = Stopwatch.StartNew();

        private static TimeSpan activatedAt;

        /// <summary>Which UWPHook is running, on which Windows: the first thing a reader of the log needs.</summary>
        public static void Header() => Guarded(() =>
        {
            var app = WindowsAppEnvironment.Current;
            Log.Information("UWPHook {Version} launching a game: Windows {WindowsBuild}, {Architecture} process, {Install} install",
                app.Version, app.WindowsBuild, app.ProcessArchitecture, app.Install);
        });

        /// <summary>What Steam asked for, and the settings that change how the launch behaves.</summary>
        public static void Request(LaunchRequest request, AppSettings settings, TimeSpan poll) => Guarded(() =>
            Log.Information(
                "Launch request: {Aumid}, package {FamilyName}, executable {Executable}, extra arguments {ExtraArguments}; "
                + "stream mode {StreamMode}, looking for the game every {PollSeconds} s",
                request.Aumid, request.PackageFamilyName, request.Executable, request.ExtraArguments,
                settings.StreamMode, poll.TotalSeconds));

        /// <summary>
        /// Every <c>Steam*</c> environment variable: what Steam told UWPHook about this launch, and the only
        /// evidence of whether it marks a streamed one. They are enumerated, never looked up by name, because
        /// which ones exist is the finding. <see cref="SteamVariables"/> decides which values may be written.
        /// </summary>
        public static void SteamEnvironment() => Guarded(() =>
        {
            var variables = SteamVariables.Safe(Environment.GetEnvironmentVariables()
                .Cast<DictionaryEntry>()
                .Where(entry => entry.Key.ToString()?.StartsWith("Steam", StringComparison.OrdinalIgnoreCase) is true)
                .Select(entry => new KeyValuePair<string, string>(entry.Key.ToString()!, entry.Value?.ToString() ?? "")));

            Log.Information("Steam environment variables ({Count}): {@SteamVariables}", variables.Count, variables);
        });

        /// <summary>
        /// Whether Steam is streaming this launch. It is worth a line of its own whatever the controller does: it
        /// says which half of the log's symptoms to expect, and it is what decides whether the game's controller
        /// layout is pinned.
        /// </summary>
        public static void Streamed(bool streamed) => Guarded(() => Log.Information(streamed
            ? "Steam is streaming this launch, so the controller reaches the game only through Steam Input"
            : "Steam is not streaming this launch"));

        /// <summary>Which controller layout Steam Input is held on, and for which app id.</summary>
        public static void InputPinned(uint appId) => Guarded(() =>
            Log.Information("Steam Input is pinned to app id {AppId}: this game's controller layout stays in force while it runs", appId));

        public static void InputUnpinned() => Guarded(() =>
            Log.Information("Steam Input is no longer pinned: the forced app id is back to 0"));

        /// <summary>
        /// A pin an earlier UWPHook left behind, undone on this start. It is written whatever this start is for,
        /// because the forced layout outlived the run that asked for it.
        /// </summary>
        public static void InputUnpinnedAfterCrash() => Guarded(() =>
            Log.Information("An earlier UWPHook left Steam Input pinned; the forced app id is back to 0"));

        /// <summary>
        /// Steam sent no app id to pin to. A Warning, because a streamed game is then played on the Desktop
        /// layout: keyboard and mouse input, whatever the controller does.
        /// </summary>
        public static void InputAppIdRefused(string? steamAppId) => Guarded(() =>
            Log.Warning("Steam Input was not pinned: {Variable} is {SteamAppId}, which is not an app id",
                SteamInputAppId.Variable, steamAppId is null ? "(not set)" : $"\"{steamAppId}\""));

        /// <summary>A step of the pin that failed, and the launch carried on without: the game matters more.</summary>
        public static void InputPinFailed(string what, Exception e) => Guarded(() =>
            Log.Warning(e, "Steam Input: {What} failed", what));

        public static void SplashShown() => Guarded(() =>
            Log.Information("Stream mode: the splash is up, and stays up for the whole session"));

        /// <summary>
        /// Whether the game ever showed a window of its own, and how long that took: what Steam re-targets its
        /// capture to, and the first thing to check when a streamed launch shows the wrong picture.
        /// </summary>
        public static void GameWindowSeen(WindowWaitOutcome outcome, string packageFamilyName, TimeSpan waited) => Guarded(() =>
        {
            switch (outcome)
            {
                case WindowWaitOutcome.GameWindowAppeared:
                    Log.Information("A window of {FamilyName} appeared {Milliseconds} ms after the splash went up",
                        packageFamilyName, Milliseconds(waited));
                    break;
                case WindowWaitOutcome.TimedOut:
                    // Warning, so the known-bad case is in a bug report's log: with no window of its own, the
                    // game has nothing for Steam to capture and the stream shows UWPHook's splash instead.
                    Log.Warning("No window of {FamilyName} appeared in {Milliseconds} ms; "
                        + "Steam has only UWPHook's splash to capture", packageFamilyName, Milliseconds(waited));
                    break;
                default:
                    Log.Information("The session ended before {FamilyName} showed a window of its own",
                        packageFamilyName);
                    break;
            }
        });

        /// <summary>How long the splash was up. It goes with the session, so this is the session's own length.</summary>
        public static void SplashClosed(TimeSpan up) => Guarded(() =>
            Log.Information("Stream mode: the splash was closed with the session, after {Milliseconds} ms", Milliseconds(up)));

        /// <summary>What Windows' activation manager answered, and how long it took to answer.</summary>
        public static void Activated(int processId, TimeSpan took)
        {
            activatedAt = Session.Elapsed;
            Guarded(() => Log.Information("Activated: process id {ProcessId}, in {Milliseconds} ms", processId, Milliseconds(took)));
        }

        public static void Foreground(ForegroundResult result) => Guarded(() =>
            Log.Information("Bringing the game to the front: {Result}", result));

        /// <summary>The game is really running: the first process of its package, and how long it kept Steam waiting.</summary>
        public static void FirstProcess(int processId, string name) => Guarded(() =>
            Log.Information("First process of the package: {ProcessId} ({ProcessName}), {Milliseconds} ms after activation",
                processId, name, Milliseconds(Session.Elapsed - activatedAt)));

        public static void PackageGone(TimeSpan grace) => Guarded(() =>
            Log.Information("No process of the package is left; it has {GraceSeconds} s to come back", grace.TotalSeconds));

        /// <summary>How the session ended, and how long Steam counted it as playing.</summary>
        public static void Finished(LaunchRequest request, SessionOutcome outcome) => Guarded(() =>
        {
            var seconds = (long)Session.Elapsed.TotalSeconds;
            switch (outcome)
            {
                case SessionOutcome.NeverStarted:
                    // Error, so it is written even at the ERROR level: a game that never ran is worth noticing.
                    Log.Error("No process of {FamilyName} was seen in the {Seconds} s after launching {Aumid}; the game may have failed to start",
                        request.PackageFamilyName, seconds, request.Aumid);
                    break;
                case SessionOutcome.WatcherFailed:
                    Log.Error("Gave up watching {Aumid} ({FamilyName}) after {Seconds} s: looking for its processes failed {Count} times in a row",
                        request.Aumid, request.PackageFamilyName, seconds, GameSession.MaxConsecutiveWatcherFailures);
                    break;
                default:
                    Log.Information("Session for {Aumid} finished: {Outcome}, after {Seconds} s", request.Aumid, outcome, seconds);
                    break;
            }
        });

        private static long Milliseconds(TimeSpan took) => (long)took.TotalMilliseconds;

        /// <summary>
        /// A launch must never fail over its own log, so a line that cannot be gathered or written is dropped. What
        /// was dropped is said in its place, which is worth more to a reader than a gap.
        /// </summary>
        private static void Guarded(Action line, [CallerMemberName] string what = "")
        {
            try
            {
                line();
            }
            catch (Exception e)
            {
                Dropped(what, e);
            }
        }

        private static void Dropped(string what, Exception e)
        {
            try
            {
                Log.Warning(e, "The launch log could not write {What}", what);
            }
            catch (Exception)
            {
                // The log itself is what failed; there is nowhere left to report it.
            }
        }
    }
}
