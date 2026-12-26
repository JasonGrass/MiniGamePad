using GamePad.Foundation;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Xunit;

namespace GamePad.Tests;

public sealed class FocusRecoveryLogTests : IDisposable
{
    private sealed class Sink(List<LogEvent> events) : ILogEventSink
    {
        public void Emit(LogEvent logEvent) => events.Add(logEvent);
    }

    private readonly List<LogEvent> _events = [];
    private readonly Logger _logger;
    private readonly FocusRecoveryLog _log;

    public FocusRecoveryLogTests()
    {
        _logger = new LoggerConfiguration().WriteTo.Sink(new Sink(_events)).CreateLogger();
        _log = new FocusRecoveryLog(_logger);
    }

    public void Dispose() => _logger.Dispose();

    [Fact]
    public void ContinuousFailuresLogImmediatelyThenEveryFiveMinutesWithCumulativeCount()
    {
        _log.Failed(0);
        Assert.Single(_events);
        for (int ms = 2000; ms <= 600_000; ms += 2000) _log.Failed(ms);

        Assert.Equal(3, _events.Count);
        Assert.Equal([1, 151, 301], _events.Select(Failures));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AutomaticOrManualRecoveryLogsOnceAndRestartsTheCount(bool attempted)
    {
        _log.Failed(1000);
        _log.Failed(3000);
        _log.Foreground(attempted);
        _log.Foreground(attempted: false);
        _log.Failed(7000);

        Assert.Equal([1, 2, 1], _events.Select(Failures));
        Assert.Equal(true, ((ScalarValue)_events[1].Properties["Foreground"]).Value);
    }

    [Fact]
    public void OnlyAnActualAttemptLogsSuccessWithoutPriorFailures()
    {
        _log.Foreground(attempted: false);
        Assert.Empty(_events);
        _log.Foreground(attempted: true);
        Assert.Equal(0, Failures(Assert.Single(_events)));
    }

    [Fact]
    public void PausingEndsTheFailureStreakWithoutReportingSuccess()
    {
        _log.Failed(1000);
        _log.Reset();
        _log.Foreground(attempted: false);
        _log.Failed(3000);
        Assert.Equal([1, 1], _events.Select(Failures));
    }

    private static int Failures(LogEvent entry) =>
        (int)((ScalarValue)entry.Properties["Failures"]).Value!;
}
