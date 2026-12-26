using Serilog;

namespace GamePad.Foundation;

public sealed class FocusRecoveryLog(ILogger logger)
{
    private const long IntervalMs = 5 * 60 * 1000;
    private long _lastReport;
    private int _failures;

    public void Failed(long now)
    {
        _failures++;
        if (_failures > 1 && now - _lastReport < IntervalMs) return;
        _lastReport = now;
        Write(false);
    }

    public void Foreground(bool attempted)
    {
        if (!attempted && _failures == 0) return;
        Write(true);
        Reset();
    }

    public void Reset() => _failures = 0;

    private void Write(bool foreground) =>
        logger.Information("Full-screen library focus recovery, foreground={Foreground}, failures={Failures}",
            foreground, _failures);
}
