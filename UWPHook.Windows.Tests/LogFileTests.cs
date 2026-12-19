using System.IO;
using System.Text;
using UWPHook.Infrastructure;
using Xunit;

namespace UWPHook.Windows.Tests;

// The log that "Copy diagnostics" quotes is written by Serilog, which keeps it open while UWPHook runs.
public sealed class LogFileTests : IDisposable
{
    private readonly string path = Path.Combine(Path.GetTempPath(), "uwphook-log-" + Guid.NewGuid().ToString("N") + ".log");

    public void Dispose()
    {
        if (File.Exists(path)) File.Delete(path);
    }

    [Fact]
    public void Tail_AMissingFile_IsEmpty() => Assert.Equal("", LogFile.Tail(path, 1024));

    [Fact]
    public void Tail_AShortLog_IsTheWholeFile()
    {
        File.WriteAllText(path, "one line\r\n");

        Assert.Equal("one line\r\n", LogFile.Tail(path, 1024));
    }

    [Fact]
    public void Tail_ALongLog_ReadsItsEnd_WithoutTheWholeFile()
    {
        var lines = string.Concat(Enumerable.Range(0, 20000).Select(i => $"line {i}\r\n"));
        File.WriteAllText(path, lines);

        var tail = LogFile.Tail(path, 1024);

        Assert.EndsWith("line 19999\r\n", tail);
        Assert.True(tail.Length < lines.Length, $"the tail is {tail.Length} of {lines.Length} characters");
    }

    [Fact]
    public void Tail_ALogSerilogHasOpenForWriting_IsStillRead()
    {
        using var open = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
        open.Write(Encoding.UTF8.GetBytes("a line while open\r\n"));
        open.Flush();

        Assert.Equal("a line while open\r\n", LogFile.Tail(path, 1024));
    }
}
