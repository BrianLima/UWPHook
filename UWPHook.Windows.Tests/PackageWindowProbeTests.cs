using System.Windows;
using UWPHook.Infrastructure;
using UWPHook.Windows.Tests.Ui;
using Xunit;

namespace UWPHook.Windows.Tests;

public class PackageWindowProbeTests
{
    [Fact]
    public void AnyVisibleWindow_NoProcessIds_IsFalse() => Assert.False(PackageWindowProbe.AnyVisibleWindow([]));

    [Fact]
    public void AnyVisibleWindow_AProcessIdNothingCanHave_IsFalse()
    {
        // Every window on the desktop is looked at here, so this also pins that none of them throws.
        Assert.False(PackageWindowProbe.AnyVisibleWindow([-1]));
    }

    [Fact]
    public void AnyVisibleWindow_AWindowOfThisProcessIsUp_IsTrue()
    {
        Window? window = null;
        try
        {
            try
            {
                window = UiThread.Run(Shown);
            }
            catch (Exception e)
            {
                Assert.Skip($"A window could not be shown on this machine (no interactive desktop?): {e.Message}");
                return;
            }

            Assert.True(PackageWindowProbe.AnyVisibleWindow([Environment.ProcessId]));
        }
        finally
        {
            if (window is not null) UiThread.Run(window.Close);
        }
    }

    private static Window Shown()
    {
        var window = new Window { Title = nameof(PackageWindowProbeTests), Width = 200, Height = 200, ShowInTaskbar = false };
        window.Show();
        return window;
    }
}
