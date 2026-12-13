namespace UWPHook.Core.Diagnostics;

/// <summary>
/// What a launch may write about Steam's own environment variables. Every name is written, because which ones Steam
/// sets is the finding the log is there for. A value is written too, unless the name says it carries who the user
/// is or how to act as them: these logs are pasted into public bug reports.
/// </summary>
public static class SteamVariables
{
    /// <summary>Stands where a value that would identify the user was.</summary>
    public const string Hidden = "(hidden)";

    /// <summary>
    /// A name containing any of these is assumed to carry an account, a session or a credential. Matched on the
    /// name, never on a list of known variables: Steam adds its own, and an unknown one must not leak by default.
    /// </summary>
    private static readonly string[] IdentifyingParts =
        ["user", "account", "login", "token", "ticket", "password", "secret", "auth"];

    /// <summary>The same variables, with every identifying value replaced by <see cref="Hidden"/>.</summary>
    public static IReadOnlyDictionary<string, string> Safe(IEnumerable<KeyValuePair<string, string>> variables) =>
        variables.ToDictionary(variable => variable.Key, variable => Identifies(variable.Key) ? Hidden : variable.Value);

    /// <summary>Whether a variable of this name is assumed to say who the user is.</summary>
    public static bool Identifies(string name) =>
        IdentifyingParts.Any(part => name.Contains(part, StringComparison.OrdinalIgnoreCase));
}
