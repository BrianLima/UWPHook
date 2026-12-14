using UWPHook.Core.Configuration;
using UWPHook.Core.Diagnostics;
using UWPHook.Core.Install;
using Xunit;

namespace UWPHook.Core.Tests.Diagnostics;

// Settings → "Copy diagnostics": what a user pastes into a bug report.
public class DiagnosticsReportTests
{
    private static readonly AppEnvironment App = new("2.15.0.0", "10.0.26100.0", "X64", InstallKind.Velopack);

    private static readonly AppSettings Settings = AppSettings.Defaults with
    {
        Seconds = 3,
        StreamMode = true,
        SteamGridDbApiKey = "0123456789abcdef0123456789abcdef",
        LogLevel = AppLogLevel.Information,
    };

    private static string Report(string log = "") => DiagnosticsReport.Compose(App, Settings, log);

    [Theory]
    [InlineData("2.15.0.0")]
    [InlineData("10.0.26100.0")]
    [InlineData("X64")]
    [InlineData("Velopack")]
    public void Compose_NamesWhichUwpHookRanWhere(string value) => Assert.Contains(value, Report());

    [Theory]
    [InlineData("Seconds = 3")]
    [InlineData("StreamMode = True")]
    [InlineData("LogLevel = Information")]
    public void Compose_HasTheSettingsTheLaunchRanWith(string value) => Assert.Contains(value, Report());

    // AppSettings prints the key as "(set)"; a report pasted into a public issue must never carry the real one.
    [Fact]
    public void Compose_NeverCarriesTheSteamGridDbKey()
    {
        var report = Report();

        Assert.DoesNotContain(Settings.SteamGridDbApiKey, report);
        Assert.Contains("(set)", report);
    }

    [Fact]
    public void Compose_QuotesTheEndOfTheLog() => Assert.Contains("the last line", Report("a line\r\nthe last line\r\n"));

    [Fact]
    public void Tail_AShortLog_IsQuotedWhole()
    {
        const string log = "a line\r\nanother line\r\n";

        Assert.Equal(log, DiagnosticsReport.Tail(log));
    }

    [Fact]
    public void Tail_ALongLog_IsCappedAtTheLimit()
    {
        var tail = DiagnosticsReport.Tail(Log(DiagnosticsReport.LogTailLimit * 2));

        Assert.True(tail.Length <= DiagnosticsReport.LogTailLimit + DiagnosticsReport.LeftOut.Length + 2,
            $"the tail is {tail.Length} characters");
    }

    [Fact]
    public void Tail_ALongLog_KeepsItsEnd_AndSaysWhatWasLeftOut()
    {
        var tail = DiagnosticsReport.Tail(Log(DiagnosticsReport.LogTailLimit * 2));

        Assert.StartsWith(DiagnosticsReport.LeftOut, tail);
        Assert.EndsWith("the last line\r\n", tail);
    }

    // A tail that started mid-line would open the report with half a timestamp.
    [Fact]
    public void Tail_ALongLog_StartsAtALineBoundary()
    {
        var lines = DiagnosticsReport.Tail(Log(DiagnosticsReport.LogTailLimit * 2)).Split("\r\n");

        Assert.Equal(DiagnosticsReport.LeftOut, lines[0]);
        Assert.Equal("a line of the log that is quite long", lines[1]);
    }

    private static string Log(int atLeast)
    {
        var lines = string.Concat(Enumerable.Repeat("a line of the log that is quite long\r\n", atLeast / 38 + 1));
        return lines + "the last line\r\n";
    }
}
