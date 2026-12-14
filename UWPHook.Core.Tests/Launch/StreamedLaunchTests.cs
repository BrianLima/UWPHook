using UWPHook.Core.Launch;
using Xunit;

namespace UWPHook.Core.Tests.Launch;

public class StreamedLaunchTests
{
    // What a real streamed launch has in its environment, next to SteamStreamingVideo, SteamStreamingAudio,
    // SteamStreamingInput, SteamStreamingMaximumResolution and SteamTenfoot.
    [Fact]
    public void Detected_SteamStreamingIsOne_IsStreamed() => Assert.True(Streamed("1"));

    [Fact]
    public void Detected_NoSteamStreamingAtAll_IsNotStreamed() => Assert.False(Streamed(null));

    [Fact]
    public void Detected_SteamStreamingIsZero_IsNotStreamed() => Assert.False(Streamed("0"));

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void Detected_SteamStreamingIsBlank_IsNotStreamed(string value) => Assert.False(Streamed(value));

    [Fact]
    public void Detected_ReadsOnlySteamStreaming() =>
        Assert.False(StreamedLaunch.Detected(name => name == "SteamStreamingInput" ? "1" : null));

    private static bool Streamed(string? value) =>
        StreamedLaunch.Detected(name => name == StreamedLaunch.Variable ? value : null);
}
