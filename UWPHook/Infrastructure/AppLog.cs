using System.IO;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using UWPHook.Core.Configuration;

namespace UWPHook.Infrastructure
{
    /// <summary>
    /// UWPHook's log: <c>%AppData%\Briano\UWPHook\application.log</c>, rotated at 10 MB, 5 files kept.
    /// Configured once at startup, so a launch from Steam (which opens no window) logs too.
    /// </summary>
    internal static class AppLog
    {
        private static readonly LoggingLevelSwitch levelSwitch = new LoggingLevelSwitch();

        /// <summary>The folder with the log, the settings and the backups; Settings → Diagnostics opens it.</summary>
        public static string Folder { get; } =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Briano", "UWPHook");

        public static string FilePath { get; } = Path.Combine(Folder, "application.log");

        /// <param name="level">The level to write at; read once the log exists, so loading the settings is logged too.</param>
        public static void Configure(Func<AppLogLevel> level)
        {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.ControlledBy(levelSwitch)
                .WriteTo.File(path: FilePath, rollOnFileSizeLimit: true, fileSizeLimitBytes: 10485760, retainedFileCountLimit: 5)
                .CreateLogger();

            // Switch to Info first so the chosen level is announced in the log, then to the chosen level.
            levelSwitch.MinimumLevel = LogEventLevel.Information;
            ApplyLevel(level());
        }

        /// <summary>Applies the level picked in Settings, or the one a launch raised it to.</summary>
        public static void ApplyLevel(AppLogLevel level)
        {
            Log.Information("Init log with {Level:l} level.", Name(level));
            levelSwitch.MinimumLevel = Minimum(level);
        }

        private static string Name(AppLogLevel level) => level switch
        {
            AppLogLevel.Information => "INFO",
            AppLogLevel.Debug => "DEBUG",
            AppLogLevel.Trace => "TRACE",
            _ => "ERROR",
        };

        private static LogEventLevel Minimum(AppLogLevel level) => level switch
        {
            AppLogLevel.Information => LogEventLevel.Information,
            AppLogLevel.Debug => LogEventLevel.Debug,
            AppLogLevel.Trace => LogEventLevel.Verbose,
            _ => LogEventLevel.Error,
        };
    }
}
