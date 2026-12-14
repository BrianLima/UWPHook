using System.Globalization;

namespace UWPHook.Core.Launch;

/// <summary>
/// The app id of the shortcut Steam started UWPHook from, as Steam leaves it in the <c>SteamAppId</c> environment
/// variable. It is the app whose controller layout Steam Input has to use while the game runs. <c>SteamGameId</c>
/// is a different, 64-bit value and is not an input app id.
/// </summary>
public static class SteamInputAppId
{
    /// <summary>The variable Steam puts the shortcut's app id in.</summary>
    public const string Variable = "SteamAppId";

    /// <summary>
    /// The app id in <paramref name="value"/>, or null when Steam sent nothing usable: no value, blank, not a
    /// plain decimal number, or zero, which is Steam's own "no app".
    /// </summary>
    public static uint? From(string? value) =>
        uint.TryParse(value?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var appId) && appId != 0
            ? appId
            : null;
}
