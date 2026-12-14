namespace UWPHook.Core.Launch;

/// <summary>
/// Whether Steam is streaming the launch (Steam Remote Play), read from the environment Steam gives UWPHook. A
/// streamed launch carries <c>SteamStreaming=1</c>, with <c>SteamStreamingVideo</c>, <c>SteamStreamingAudio</c>,
/// <c>SteamStreamingInput</c>, <c>SteamStreamingMaximumResolution</c> and <c>SteamTenfoot</c> beside it; a launch
/// played at the PC itself has none of them.
///
/// It decides whether the game's controller layout is worth pinning: streamed, the pad exists only as Steam Input's
/// virtual device, so its layout is the whole input path, while at the PC the game reads the pad itself and Steam
/// Input never comes between them.
/// </summary>
public static class StreamedLaunch
{
    /// <summary>The variable Steam sets for a streamed launch.</summary>
    public const string Variable = "SteamStreaming";

    /// <summary>The one value of <see cref="Variable"/> that says Steam is not streaming.</summary>
    private const string NotStreaming = "0";

    /// <summary>
    /// True when <paramref name="environment"/> has <see cref="Variable"/> set to anything but 0. Steam writes 1;
    /// a value nobody has seen yet counts as streaming, because that is the case the controller needs.
    /// </summary>
    /// <param name="environment">Reads an environment variable, or null when it is not set.</param>
    public static bool Detected(Func<string, string?> environment) =>
        environment(Variable)?.Trim() is { Length: > 0 } value && value != NotStreaming;
}
