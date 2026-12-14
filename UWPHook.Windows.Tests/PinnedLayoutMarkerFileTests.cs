using System.IO;
using UWPHook.Infrastructure;
using Xunit;

namespace UWPHook.Windows.Tests;

// The record that says UWPHook pinned Steam Input and has not reset it; it lives next to settings.json.
public sealed class PinnedLayoutMarkerFileTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "uwphook-pin-" + Guid.NewGuid().ToString("N"));

    private string MarkerPath => Path.Combine(folder, "nested", "steam-input-pinned");

    public void Dispose()
    {
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public void Exists_WithoutTheFile_IsFalse() => Assert.False(new PinnedLayoutMarkerFile(MarkerPath).Exists());

    [Fact]
    public void Write_MakesTheFolderAndTheFile()
    {
        var marker = new PinnedLayoutMarkerFile(MarkerPath);

        marker.Write();

        Assert.True(marker.Exists());
        Assert.True(File.Exists(MarkerPath));
    }

    [Fact]
    public void Write_Twice_KeepsTheRecord()
    {
        var marker = new PinnedLayoutMarkerFile(MarkerPath);

        marker.Write();
        marker.Write();

        Assert.True(marker.Exists());
    }

    [Fact]
    public void Delete_RemovesTheRecord()
    {
        var marker = new PinnedLayoutMarkerFile(MarkerPath);
        marker.Write();

        marker.Delete();

        Assert.False(marker.Exists());
    }

    // The reset runs on every start, so deleting a record that is not there is the usual case.
    [Fact]
    public void Delete_WithoutTheFile_DoesNothing() => new PinnedLayoutMarkerFile(MarkerPath).Delete();
}
