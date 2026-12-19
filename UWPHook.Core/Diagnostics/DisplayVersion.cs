namespace UWPHook.Core.Diagnostics;

/// <summary>
/// The version to show a person: the one they can match against a release. .NET keeps two, and they differ for a
/// prerelease — the assembly version is numeric only, so 2.15.0-rc.2 and 2.15.0 are both "2.15.0.0" there, which
/// is exactly the pair someone reporting a bug has to tell apart. The informational version keeps the suffix.
/// </summary>
public static class DisplayVersion
{
    /// <summary>Separates SemVer build metadata, which .NET appends as "+&lt;commit&gt;" and nobody needs to read.</summary>
    private const char BuildMetadata = '+';

    /// <summary>
    /// <paramref name="informational"/> without its build metadata, falling back to <paramref name="assembly"/>
    /// and then to <see cref="AppEnvironment.Unknown"/>. A value that is only build metadata counts as missing.
    /// </summary>
    public static string Of(string? informational, string? assembly) =>
        Trimmed(informational?.Split(BuildMetadata)[0]) ?? Trimmed(assembly) ?? AppEnvironment.Unknown;

    private static string? Trimmed(string? value) => value?.Trim() is { Length: > 0 } text ? text : null;
}
