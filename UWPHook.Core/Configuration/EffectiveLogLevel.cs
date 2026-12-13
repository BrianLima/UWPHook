namespace UWPHook.Core.Configuration;

/// <summary>
/// The level the log really writes at. A launch from Steam opens no window and has nobody watching, so its log is
/// the only account of what happened: it never writes less than <see cref="LaunchFloor"/>, whatever Settings says.
/// A normal start (the games window) writes at the level the user picked.
/// </summary>
public static class EffectiveLogLevel
{
    /// <summary>
    /// The least a launch writes. Most users never change the level, and the default (<see cref="AppLogLevel.Error"/>)
    /// leaves their log with nothing but the line that says the log was started.
    /// </summary>
    public const AppLogLevel LaunchFloor = AppLogLevel.Information;

    /// <summary>
    /// The level to write at. <see cref="AppLogLevel"/> is ordered from the least to the most verbose, so the floor
    /// only ever raises the level: a user who asked for DEBUG or TRACE still gets it in a launch.
    /// </summary>
    public static AppLogLevel Of(AppLogLevel configured, bool isLaunch) =>
        isLaunch && configured < LaunchFloor ? LaunchFloor : configured;
}
