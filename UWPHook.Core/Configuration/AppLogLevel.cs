namespace UWPHook.Core.Configuration;

/// <summary>
/// How much UWPHook writes to application.log (Settings → log level), from the least to the most verbose.
/// The order is the order of the combo box in Settings, and <see cref="EffectiveLogLevel"/> compares levels by it.
/// </summary>
public enum AppLogLevel
{
    Error,
    Information,
    Debug,
    Trace,
}
