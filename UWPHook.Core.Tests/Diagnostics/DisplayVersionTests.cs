using UWPHook.Core.Diagnostics;
using Xunit;

namespace UWPHook.Core.Tests.Diagnostics;

// Which version a bug report shows, where a prerelease and its final release share one assembly version.
public class DisplayVersionTests
{
    [Fact]
    public void Of_PrefersTheInformationalVersion_WhichKeepsThePrereleaseSuffix() =>
        Assert.Equal("2.15.0-rc.2", DisplayVersion.Of("2.15.0-rc.2", "2.15.0.0"));

    [Fact]
    public void Of_DropsTheBuildMetadataDotNetAppends() =>
        Assert.Equal("2.15.0-rc.2", DisplayVersion.Of("2.15.0-rc.2+1a2b3c4d", "2.15.0.0"));

    [Fact]
    public void Of_WithoutAnInformationalVersion_FallsBackToTheAssemblyVersion() =>
        Assert.Equal("2.15.0.0", DisplayVersion.Of(null, "2.15.0.0"));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("+1a2b3c4d")]
    public void Of_WithNothingUsableInTheInformationalVersion_FallsBackToTheAssemblyVersion(string informational) =>
        Assert.Equal("2.15.0.0", DisplayVersion.Of(informational, "2.15.0.0"));

    [Fact]
    public void Of_WithNeither_IsUnknown() =>
        Assert.Equal(AppEnvironment.Unknown, DisplayVersion.Of(null, null));
}
