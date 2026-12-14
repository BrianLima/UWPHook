using UWPHook.Core.Launch;
using Xunit;

namespace UWPHook.Core.Tests.Launch;

public class SteamInputAppIdTests
{
    // What Steam really passes for a non-Steam shortcut: the Fallout 76 shortcut's own app id.
    [Fact]
    public void From_TheAppIdSteamPasses_IsThatAppId() => Assert.Equal(2674906249u, SteamInputAppId.From("2674906249"));

    [Fact]
    public void From_AnAppIdWithWhitespaceAroundIt_IsThatAppId() => Assert.Equal(413080u, SteamInputAppId.From(" 413080\r\n"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData("not-a-number")]
    [InlineData("0")]
    [InlineData("-1492419158")]
    [InlineData("+413080")]
    [InlineData("413080.5")]
    [InlineData("2,674,906,249")]
    [InlineData("0x64A58")] // Steam writes app ids in decimal
    [InlineData("18446744073709551615")] // SteamGameId's 64-bit form does not fit an app id
    public void From_AnythingThatIsNotAnAppId_IsNothing(string? value) => Assert.Null(SteamInputAppId.From(value));
}
