using UWPHook.Core.Configuration;
using Xunit;

namespace UWPHook.Core.Tests.Configuration;

// A launch from Steam opens no window: the log is the only account of what happened. Almost nobody changes the
// level, so at the default (ERROR) a user's log holds nothing but "Init log with ERROR level." lines.
public class EffectiveLogLevelTests
{
    [Theory]
    [InlineData(AppLogLevel.Error, AppLogLevel.Information)]
    [InlineData(AppLogLevel.Information, AppLogLevel.Information)]
    public void ALaunch_WritesAtLeastAtInformation(AppLogLevel configured, AppLogLevel effective) =>
        Assert.Equal(effective, EffectiveLogLevel.Of(configured, isLaunch: true));

    // A user who asked for more still gets more: the floor raises the level, it never lowers it.
    [Theory]
    [InlineData(AppLogLevel.Debug)]
    [InlineData(AppLogLevel.Trace)]
    public void ALaunch_KeepsAMoreVerboseChoice(AppLogLevel configured) =>
        Assert.Equal(configured, EffectiveLogLevel.Of(configured, isLaunch: true));

    [Theory]
    [InlineData(AppLogLevel.Error)]
    [InlineData(AppLogLevel.Information)]
    [InlineData(AppLogLevel.Debug)]
    [InlineData(AppLogLevel.Trace)]
    public void ANormalStart_WritesAtTheLevelTheUserPicked(AppLogLevel configured) =>
        Assert.Equal(configured, EffectiveLogLevel.Of(configured, isLaunch: false));

    // The floor is compared by the enum's order, so the order has to be least to most verbose.
    [Fact]
    public void TheLevels_AreOrderedFromTheLeastToTheMostVerbose() =>
        Assert.Equal(
            [AppLogLevel.Error, AppLogLevel.Information, AppLogLevel.Debug, AppLogLevel.Trace],
            Enum.GetValues<AppLogLevel>().Order());
}
