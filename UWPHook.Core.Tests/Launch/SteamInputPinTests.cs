using UWPHook.Core.Launch;
using Xunit;

namespace UWPHook.Core.Tests.Launch;

public class SteamInputPinTests
{
    private const string ShortcutAppId = "2674906249";
    private const uint Shortcut = 2674906249;

    private readonly FakeLayout _layout = new();
    private readonly FakeMarker _marker = new();
    private readonly List<uint> _pinned = [];
    private readonly List<string?> _refused = [];
    private readonly List<string> _failed = [];
    private int _unpinned;
    private int _unpinnedAfterCrash;

    [Fact]
    public void Pin_WithTheShortcutsAppId_PinsItsLayout_AndRecordsThatItDid()
    {
        NewPin().Pin(ShortcutAppId, streaming: true);

        Assert.Equal([Shortcut], _layout.Pinned);
        Assert.True(_marker.Exists());
        Assert.Equal([Shortcut], _pinned);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("not-a-number")]
    [InlineData("0")]
    public void Pin_WithoutAnAppIdToPinTo_PinsNothing_AndSaysWhatSteamSent(string? steamAppId)
    {
        NewPin().Pin(steamAppId, streaming: true);

        Assert.Empty(_layout.Pinned);
        Assert.False(_marker.Exists());
        Assert.Equal([steamAppId], _refused);
        Assert.Empty(_failed);
    }

    [Fact]
    public void Unpin_AfterAPin_ResetsTheLayout_AndRemovesTheRecord()
    {
        var pin = NewPin();
        pin.Pin(ShortcutAppId, streaming: true);

        pin.Unpin();

        Assert.Equal(1, _layout.Unpins);
        Assert.False(_marker.Exists());
        Assert.Equal(1, _unpinned);
    }

    [Fact]
    public void Unpin_WithoutAPinOfItsOwn_ResetsNothing()
    {
        NewPin().Unpin();

        Assert.Equal(0, _layout.Unpins);
        Assert.Equal(0, _unpinned);
    }

    [Fact]
    public void Unpin_Twice_ResetsOnce()
    {
        var pin = NewPin();
        pin.Pin(ShortcutAppId, streaming: true);

        pin.Unpin();
        pin.Unpin();

        Assert.Equal(1, _layout.Unpins);
    }

    [Fact]
    public void UnpinAfterCrash_WithARecordFromAnEarlierRun_ResetsTheLayout_AndRemovesTheRecord()
    {
        _marker.Write();

        NewPin().UnpinAfterCrash();

        Assert.Equal(1, _layout.Unpins);
        Assert.False(_marker.Exists());
        Assert.Equal(1, _unpinnedAfterCrash);
    }

    // A layout the user pinned themselves has no record of UWPHook's, and must be left alone.
    [Fact]
    public void UnpinAfterCrash_WithNoRecord_ResetsNothing()
    {
        NewPin().UnpinAfterCrash();

        Assert.Equal(0, _layout.Unpins);
        Assert.Equal(0, _unpinnedAfterCrash);
    }

    // At the PC the game reads the pad itself, so pinning a layout would change Steam Input for nothing.
    [Fact]
    public void Pin_WhenTheLaunchIsNotStreamed_PinsNothing_AndResetsNothing()
    {
        var pin = NewPin();

        pin.Pin(ShortcutAppId, streaming: false);
        pin.Unpin();

        Assert.Empty(_layout.Pinned);
        Assert.Equal(0, _layout.Unpins);
        Assert.False(_marker.Exists());
        Assert.Empty(_refused);
    }

    [Fact]
    public void Pin_WhenTheLaunchIsNotStreamed_SaysNothingAboutTheAppId()
    {
        NewPin().Pin(null, streaming: false);

        Assert.Empty(_refused);
        Assert.Empty(_failed);
    }

    [Fact]
    public void Pin_WhenTheSettingIsOff_PinsNothing_AndResetsNothing()
    {
        var pin = NewPin(enabled: false);

        pin.Pin(ShortcutAppId, streaming: true);
        pin.Unpin();

        Assert.Empty(_layout.Pinned);
        Assert.Equal(0, _layout.Unpins);
        Assert.False(_marker.Exists());
        Assert.Empty(_refused);
    }

    // Turning the setting off must not strand a pin UWPHook made before it was turned off.
    [Fact]
    public void UnpinAfterCrash_WhenTheSettingIsOff_StillUndoesAnEarlierRunsPin()
    {
        _marker.Write();

        NewPin(enabled: false).UnpinAfterCrash();

        Assert.Equal(1, _layout.Unpins);
        Assert.False(_marker.Exists());
    }

    [Fact]
    public void Pin_WhenSteamCannotBeAsked_SaysSo_AndLeavesNothingToUndo()
    {
        _layout.PinFails = new InvalidOperationException("no steam:// handler");
        var pin = NewPin();

        pin.Pin(ShortcutAppId, streaming: true);
        pin.Unpin();

        Assert.False(_marker.Exists());
        Assert.Equal(0, _layout.Unpins);
        Assert.Empty(_pinned);
        Assert.Single(_failed);
    }

    [Fact]
    public void Pin_WhenTheRecordCannotBeWritten_StillPins_AndStillResets()
    {
        _marker.WriteFails = new IOException("the folder is read-only");
        var pin = NewPin();

        pin.Pin(ShortcutAppId, streaming: true);
        pin.Unpin();

        Assert.Equal([Shortcut], _layout.Pinned);
        Assert.Equal(1, _layout.Unpins);
        Assert.Single(_failed);
    }

    // The record is the only thing that gets the pin undone later, so a failed reset keeps it.
    [Fact]
    public void Unpin_WhenTheResetFails_KeepsTheRecord_SoTheNextStartUndoesThePin()
    {
        _layout.UnpinFails = new InvalidOperationException("steam is gone");
        var pin = NewPin();
        pin.Pin(ShortcutAppId, streaming: true);

        pin.Unpin();

        Assert.True(_marker.Exists());
        Assert.Equal(0, _unpinned);
        Assert.Single(_failed);
    }

    [Fact]
    public void UnpinAfterCrash_WhenTheRecordCannotBeRead_ResetsNothing()
    {
        _marker.ExistsFails = new UnauthorizedAccessException("access denied");

        NewPin().UnpinAfterCrash();

        Assert.Equal(0, _layout.Unpins);
        Assert.Single(_failed);
    }

    private SteamInputPin NewPin(bool enabled = true) => new(_layout, _marker, enabled)
    {
        OnPinned = _pinned.Add,
        OnUnpinned = () => _unpinned++,
        OnUnpinnedAfterCrash = () => _unpinnedAfterCrash++,
        OnAppIdRefused = _refused.Add,
        OnFailed = (what, _) => _failed.Add(what),
    };

    private sealed class FakeLayout : ISteamInputLayout
    {
        public List<uint> Pinned { get; } = [];

        public int Unpins { get; private set; }

        public Exception? PinFails { get; set; }

        public Exception? UnpinFails { get; set; }

        public void PinTo(uint appId)
        {
            if (PinFails is not null) throw PinFails;
            Pinned.Add(appId);
        }

        public void Unpin()
        {
            if (UnpinFails is not null) throw UnpinFails;
            Unpins++;
        }
    }

    private sealed class FakeMarker : IPinnedLayoutMarker
    {
        private bool written;

        public Exception? ExistsFails { get; set; }

        public Exception? WriteFails { get; set; }

        public bool Exists() => ExistsFails is null ? written : throw ExistsFails;

        public void Write()
        {
            if (WriteFails is not null) throw WriteFails;
            written = true;
        }

        public void Delete() => written = false;
    }
}
