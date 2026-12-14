using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Serilog;
using UWPHook.Core.Diagnostics;
using UWPHook.Core.Install;

namespace UWPHook.Infrastructure
{
    /// <summary>
    /// Which UWPHook is running, on which Windows, worked out once. Nothing here may fail a launch, so a value
    /// that cannot be read is <see cref="AppEnvironment.Unknown"/> instead.
    /// </summary>
    internal static class WindowsAppEnvironment
    {
        public static AppEnvironment Current { get; } = new(
            Read(() => Assembly.GetExecutingAssembly().GetName().Version?.ToString()),
            Read(() => Environment.OSVersion.Version.ToString()),
            Read(() => RuntimeInformation.ProcessArchitecture.ToString()),
            Install());

        private static string Read(Func<string?> value, [CallerArgumentExpression(nameof(value))] string what = "")
        {
            try
            {
                return value() is { Length: > 0 } read ? read : AppEnvironment.Unknown;
            }
            catch (Exception e)
            {
                Log.Warning(e, "{What} could not be read for the log", what);
                return AppEnvironment.Unknown;
            }
        }

        private static InstallKind Install()
        {
            try
            {
                return InstallLayout.KindOf(Environment.ProcessPath);
            }
            catch (Exception e)
            {
                Log.Warning(e, "Where UWPHook runs from could not be read for the log");
                return InstallKind.Unknown;
            }
        }
    }
}
