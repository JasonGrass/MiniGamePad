namespace GamePad.Business;

public enum CoverQuality { Failed, Temporary, Stable }

public sealed record CoverCaptureResult(CoverQuality Quality, byte[] Png);

public sealed class CoverCaptureStrategy
{
    public const int Version = 1;
    public const int TimeoutMs = 15000;
    public const int WindowSettleMs = 500;
    public const int SampleIntervalMs = 250;
    private const int WarmupMs = 3000;
    private const int StableMs = 1500;
    private const int ConfirmationMs = 1000;
    private const int Columns = 64, Rows = 48;

    private long? _firstPicture;
    private long _lastSample, _stableSince;
    private uint[]? _anchor, _previous;
    private int _bestScore;

    public CoverQuality Quality { get; private set; }

    // The caller retains just the selected bitmap. A new scene must earn its own
    // candidate, even if the previous scene had a brighter, more detailed logo.
    public bool Observe(long elapsedMs, ReadOnlySpan<uint> pixels, int width, int height)
    {
        if (elapsedMs >= TimeoutMs || Quality == CoverQuality.Stable) return false;
        var sample = new uint[Columns * Rows];
        int score = Sample(pixels, width, height, sample);
        if (score == 0)
        {
            _anchor = null;
            return false;
        }

        _firstPicture ??= elapsedMs;
        Quality = CoverQuality.Temporary;
        if (elapsedMs - _firstPicture >= WarmupMs)
        {
            if (_anchor == null || elapsedMs - _lastSample > 2 * SampleIntervalMs
                || Changed(_previous!, sample, 8) || Changed(_anchor, sample, 12))
            {
                _anchor = sample;
                _stableSince = elapsedMs;
                _bestScore = 0;
            }
            _previous = sample;
            _lastSample = elapsedMs;
            if (elapsedMs - _stableSince >= StableMs + ConfirmationMs)
                Quality = CoverQuality.Stable;
        }

        if (score <= _bestScore) return false;
        _bestScore = score;
        return true;
    }

    private static int Sample(ReadOnlySpan<uint> pixels, int width, int height, Span<uint> sample)
    {
        // Center the grid inside the game, away from window chrome and pillarboxing.
        int h = height * 9 / 10, w = Math.Min(width * 9 / 10, h * 4 / 3);
        int min = 255, max = 0, bright = 0, detail = 0;
        for (int row = 0; row < Rows; row++)
        {
            int y = (height - h) / 2 + (2 * row + 1) * h / (2 * Rows);
            for (int col = 0; col < Columns; col++)
            {
                int x = (width - w) / 2 + (2 * col + 1) * w / (2 * Columns);
                int i = row * Columns + col;
                uint color = pixels[y * width + x] & 0xffffff;
                int luma = (int)((77 * (color >> 16) + 150 * (color >> 8 & 255) + 29 * (color & 255)) >> 8);
                sample[i] = color | ((uint)luma << 24);
                min = Math.Min(min, luma);
                max = Math.Max(max, luma);
                if (luma > 36) bright++;
                if (col > 0) detail += Math.Abs(luma - (int)(sample[i - 1] >> 24));
                if (row > 0) detail += Math.Abs(luma - (int)(sample[i - Columns] >> 24));
            }
        }
        // Reject near-solid frames and sparse loading indicators. Prefer high contrast and visible edges.
        if (bright < sample.Length / 30 || max - min < 40 || detail < 3000) return 0;
        return detail + (max - min) * 64 + bright;
    }

    private static bool Changed(uint[] previous, uint[] current, int percent)
    {
        int count = 0;
        for (int i = 0; i < current.Length; i++)
        {
            uint a = previous[i], b = current[i];
            if (Math.Abs((int)(a >> 24) - (int)(b >> 24)) > 20
                || Math.Abs((byte)a - (byte)b) > 40
                || Math.Abs((byte)(a >> 8) - (byte)(b >> 8)) > 40
                || Math.Abs((byte)(a >> 16) - (byte)(b >> 16)) > 40)
                count++;
        }
        return count * 100 > current.Length * percent;
    }
}
