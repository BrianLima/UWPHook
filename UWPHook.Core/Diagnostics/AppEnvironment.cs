using UWPHook.Core.Install;

namespace UWPHook.Core.Diagnostics;

/// <summary>
/// Which UWPHook is running, on which Windows: the header of a launch's log and of the diagnostics report.
/// Every value is read best-effort, so a value that could not be read is <see cref="Unknown"/> rather than missing.
/// </summary>
/// <param name="Version">UWPHook's version, e.g. "2.15.0.0".</param>
/// <param name="WindowsBuild">The Windows version with its build number, e.g. "10.0.26100.0".</param>
/// <param name="ProcessArchitecture">What this process runs as ("X64", "Arm64"), which on Arm is not the machine's.</param>
/// <param name="Install">Where UWPHook runs from.</param>
public sealed record AppEnvironment(string Version, string WindowsBuild, string ProcessArchitecture, InstallKind Install)
{
    /// <summary>What a value that could not be read is reported as; nothing here is worth failing a launch over.</summary>
    public const string Unknown = "unknown";
}
