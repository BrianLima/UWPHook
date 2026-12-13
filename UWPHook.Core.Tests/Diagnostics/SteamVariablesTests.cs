using UWPHook.Core.Diagnostics;
using Xunit;

namespace UWPHook.Core.Tests.Diagnostics;

// What the launch trail may say about Steam's environment variables, which users paste into public bug reports.
public class SteamVariablesTests
{
    private static IReadOnlyDictionary<string, string> Safe(params (string Name, string Value)[] variables) =>
        SteamVariables.Safe(variables.Select(variable => new KeyValuePair<string, string>(variable.Name, variable.Value)));

    [Theory]
    [InlineData("SteamUser")]
    [InlineData("SteamAppUser")]
    [InlineData("SteamAccountName")]
    [InlineData("SteamLoginSecure")]
    [InlineData("SteamAuthTicket")]
    [InlineData("steamuser")]
    public void Safe_HidesAValueWhoseNameSaysWhoTheUserIs(string name)
    {
        var safe = Safe((name, "brianlima"));

        Assert.Equal(SteamVariables.Hidden, safe[name]);
        Assert.DoesNotContain("brianlima", safe.Values);
    }

    [Theory]
    [InlineData("SteamAppId", "1091500")]
    [InlineData("SteamGameId", "1091500")]
    [InlineData("SteamClientLaunch", "1")]
    [InlineData("SteamPath", "c:/program files (x86)/steam")]
    [InlineData("SteamStreamingDeviceType", "steamdeck")]
    public void Safe_KeepsAValueThatOnlySaysWhatWasLaunched(string name, string value) =>
        Assert.Equal(value, Safe((name, value))[name]);

    // The names are the point: a variable nobody knew about is the finding, and its name alone never identifies anyone.
    [Fact]
    public void Safe_KeepsEveryName()
    {
        var safe = Safe(("SteamAppId", "1091500"), ("SteamUser", "brianlima"));

        Assert.Equal(new[] { "SteamAppId", "SteamUser" }, safe.Keys.Order());
    }

    [Fact]
    public void Safe_OfNothing_IsEmpty() => Assert.Empty(Safe());
}
