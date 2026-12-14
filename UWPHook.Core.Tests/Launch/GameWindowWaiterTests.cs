using Microsoft.Extensions.Time.Testing;
using UWPHook.Core.Launch;
using UWPHook.Core.Tests.Time;
using Xunit;

namespace UWPHook.Core.Tests.Launch;

public class GameWindowWaiterTests
{
    private const string Family = "Microsoft.Chelan_8wekyb3d8bbwe";
    private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan Cap = TimeSpan.FromSeconds(60);

    private readonly FakeTimeProvider _time = new();
    private readonly SteppedTime _stepped;
    private readonly FakeWindows _windows;

    public GameWindowWaiterTests()
    {
        _stepped = new SteppedTime(_time);
        _windows = new FakeWindows(_time);
    }

    [Fact]
    public async Task Wait_WindowAlreadyUp_ReturnsOnTheFirstLook()
    {
        _windows.WindowFrom(Family, 0);

        var outcome = await Drive(NewWaiter().WaitAsync(Family, Poll, Cap, Ct));

        Assert.Equal(WindowWaitOutcome.GameWindowAppeared, outcome);
        Assert.Equal(TimeSpan.Zero, _windows.Elapsed);
        Assert.Single(_windows.Looks);
    }

    [Fact]
    public async Task Wait_WindowAppearsWhileWaiting_ReturnsAsSoonAsItDoes()
    {
        _windows.WindowFrom(Family, 10);

        var outcome = await Drive(NewWaiter().WaitAsync(Family, Poll, Cap, Ct));

        Assert.Equal(WindowWaitOutcome.GameWindowAppeared, outcome);
        Assert.Equal(TimeSpan.FromSeconds(10), _windows.Elapsed);
    }

    [Fact]
    public async Task Wait_NoWindowEver_TimesOutAtTheCapAndNotBefore()
    {
        var outcome = await Drive(NewWaiter().WaitAsync(Family, Poll, Cap, Ct));

        Assert.Equal(WindowWaitOutcome.TimedOut, outcome);
        Assert.Equal(Cap, _windows.Elapsed);
    }

    [Fact]
    public async Task Wait_WindowAppearsAfterTheCap_TimesOut()
    {
        _windows.WindowFrom(Family, 70);

        var outcome = await Drive(NewWaiter().WaitAsync(Family, Poll, Cap, Ct));

        Assert.Equal(WindowWaitOutcome.TimedOut, outcome);
        Assert.Equal(Cap, _windows.Elapsed);
    }

    [Fact]
    public async Task Wait_OnlyAnotherPackageHasAWindow_TimesOut()
    {
        _windows.WindowFrom("Microsoft.SunriseBaseGame_8wekyb3d8bbwe", 0);

        var outcome = await Drive(NewWaiter().WaitAsync(Family, Poll, Cap, Ct));

        Assert.Equal(WindowWaitOutcome.TimedOut, outcome);
    }

    [Fact]
    public async Task Wait_LooksOncePerPollIntervalUntilTheCap()
    {
        await Drive(NewWaiter().WaitAsync(Family, Poll, Cap, Ct));

        Assert.Equal(Enumerable.Range(0, (int)(Cap / Poll) + 1).Select(step => Poll * step), _windows.Looks);
    }

    [Fact]
    public async Task Wait_ProbeAlwaysThrows_ReportsEveryError_AndStillTimesOutAtTheCap()
    {
        // The game has a window from the start; every look at it fails, which must not end the wait early.
        _windows.WindowFrom(Family, 0);
        _windows.Failing(from: 0, until: 600);
        var errors = new List<Exception>();

        var outcome = await Drive(NewWaiter(errors.Add).WaitAsync(Family, Poll, Cap, Ct));

        Assert.Equal(WindowWaitOutcome.TimedOut, outcome);
        Assert.Equal(Cap, _windows.Elapsed);
        Assert.Equal(_windows.Looks.Count, errors.Count);
    }

    [Fact]
    public async Task Wait_ProbeThrowsBriefly_KeepsWaiting_AndSeesTheWindowAfterwards()
    {
        _windows.WindowFrom(Family, 10);
        _windows.Failing(from: 0, until: 20);
        var errors = new List<Exception>();

        var outcome = await Drive(NewWaiter(errors.Add).WaitAsync(Family, Poll, Cap, Ct));

        Assert.Equal(WindowWaitOutcome.GameWindowAppeared, outcome);
        Assert.Equal(TimeSpan.FromSeconds(20), _windows.Elapsed);
        Assert.NotEmpty(errors);
    }

    [Fact]
    public async Task Wait_AlreadyCancelled_ReturnsCancelledWithoutLooking()
    {
        _windows.WindowFrom(Family, 0);
        using var ended = new CancellationTokenSource();
        await ended.CancelAsync();

        var outcome = await Drive(NewWaiter().WaitAsync(Family, Poll, Cap, ended.Token));

        Assert.Equal(WindowWaitOutcome.Cancelled, outcome);
        Assert.Empty(_windows.Looks);
    }

    // The session can end before any window appears (the game failed to start, or exited at once). The splash
    // must not stay up for the rest of the cap, so the wait ends with the session rather than on the clock.
    [Fact]
    public async Task Wait_CancelledWhileWaiting_ReturnsCancelledBeforeTheCap()
    {
        using var ended = new CancellationTokenSource();
        _windows.BeforeEachLook = () =>
        {
            if (_windows.Looks.Count == 3) ended.Cancel();
        };

        var outcome = await Drive(NewWaiter().WaitAsync(Family, Poll, Cap, ended.Token));

        Assert.Equal(WindowWaitOutcome.Cancelled, outcome);
        Assert.True(_windows.Elapsed < Cap, $"gave up at {_windows.Elapsed}, which is not before the {Cap} cap");
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private GameWindowWaiter NewWaiter(Action<Exception>? onProbeError = null) =>
        new(_windows, _stepped) { OnProbeError = onProbeError ?? (_ => { }) };

    /// <summary>Moves the fake clock one poll forward each time the wait waits for its next look, until it finishes.</summary>
    private Task<WindowWaitOutcome> Drive(Task<WindowWaitOutcome> wait) => _stepped.RunAsync(wait, Poll, Ct);

    /// <summary>Windows that appear at a moment in fake time, measured from when the fake was created.</summary>
    private sealed class FakeWindows(FakeTimeProvider time) : IPackageWindowProbe
    {
        private readonly DateTimeOffset _start = time.GetUtcNow();
        private readonly List<(string Family, TimeSpan From)> _windows = [];
        private readonly List<(TimeSpan From, TimeSpan Until)> _failures = [];

        /// <summary>When each look happened, so a test can pin how often the wait looks.</summary>
        public List<TimeSpan> Looks { get; } = [];

        /// <summary>Run at the start of each look, so a test can cancel while the wait is running.</summary>
        public Action BeforeEachLook { get; set; } = () => { };

        public TimeSpan Elapsed => time.GetUtcNow() - _start;

        public void WindowFrom(string family, int seconds) => _windows.Add((family, TimeSpan.FromSeconds(seconds)));

        /// <summary>Every look in [from, until) throws, like a probe hitting a transient Windows error.</summary>
        public void Failing(int from, int until) => _failures.Add((TimeSpan.FromSeconds(from), TimeSpan.FromSeconds(until)));

        public bool AnyWindow(string packageFamilyName)
        {
            BeforeEachLook();
            var now = Elapsed;
            Looks.Add(now);
            if (_failures.Any(failure => failure.From <= now && now < failure.Until))
                throw new InvalidOperationException($"the window probe failed at {now}");

            return _windows.Any(window => window.Family == packageFamilyName && window.From <= now);
        }
    }
}
