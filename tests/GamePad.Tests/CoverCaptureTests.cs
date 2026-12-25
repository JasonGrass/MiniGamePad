using GamePad.Business;
using GamePad.Business.Game;
using GamePad.Business.Models;
using Xunit;

namespace GamePad.Tests;

public sealed class CoverCaptureTests
{
    // A title on a dark background with optional blinking text below it.
    private static uint[] Title(uint color = 0xeeeeee, bool prompt = false)
    {
        var pixels = new uint[320 * 240];
        for (int y = 50; y < 130; y++)
            Array.Fill(pixels, color, y * 320 + 70, 180);
        if (prompt)
            for (int y = 160; y < 170; y++)
                Array.Fill(pixels, 0xffffffu, y * 320 + 110, 100);
        return pixels;
    }

    [Fact]
    public void BlankFramesDoNotStartWarmupAndBlinkingPromptWinsAfterConfirmation()
    {
        var strategy = new CoverCaptureStrategy();
        var black = new uint[320 * 240];
        var white = Enumerable.Repeat(0xffffffu, black.Length).ToArray();
        for (int t = 0; t < 4000; t += 250)
            Assert.False(strategy.Observe(t, t < 2000 ? black : white, 320, 240));
        Assert.Equal(CoverQuality.Failed, strategy.Quality);
        var logo = Title(0xff0000);
        var title = Title();
        var prompt = Title(prompt: true);
        uint[]? selected = null;
        for (int t = 4000; t <= 9500; t += 250)
        {
            var frame = t < 7000 ? logo : t % 500 == 0 ? title : prompt;
            if (strategy.Observe(t, frame, 320, 240)) selected = frame;
            Assert.Equal(t < 9500 ? CoverQuality.Temporary : CoverQuality.Stable, strategy.Quality);
        }
        Assert.Same(prompt, selected);
    }

    [Fact]
    public void TransitionDuringConfirmationRestartsTheWholeStableInterval()
    {
        var strategy = new CoverCaptureStrategy();
        for (int t = 0; t <= 7500; t += 250)
        {
            strategy.Observe(t, t < 5000 ? Title() : Title(0x00ff00), 320, 240);
            Assert.Equal(t < 7500 ? CoverQuality.Temporary : CoverQuality.Stable, strategy.Quality);
        }
    }

    [Fact]
    public void MissingOrBlankSamplesBreakContinuity()
    {
        var strategy = new CoverCaptureStrategy();
        var frame = Title();
        for (int t = 0; t <= 5000; t += 250)
            strategy.Observe(t, frame, 320, 240);
        strategy.Observe(7000, frame, 320, 240);
        Assert.Equal(CoverQuality.Temporary, strategy.Quality);
        for (int t = 7250; t <= 9750; t += 250)
            strategy.Observe(t, t == 9000 ? new uint[320 * 240] : frame, 320, 240);
        Assert.Equal(CoverQuality.Temporary, strategy.Quality);
    }

    [Fact]
    public void ConfirmationAtTheDeadlineDoesNotCertifyTheCandidate()
    {
        var strategy = new CoverCaptureStrategy();
        var frame = Title();
        for (int t = 9500; t <= 15000; t += 250)
            strategy.Observe(t, frame, 320, 240);
        Assert.Equal(CoverQuality.Temporary, strategy.Quality);
    }

    [Fact]
    public void GradualFadesAndContinuousAnimationNeverQualify()
    {
        var strategy = new CoverCaptureStrategy();
        for (int t = 0; t < 15000; t += 250)
        {
            uint shade = (uint)(80 + t / 250 % 20 * 7);
            strategy.Observe(t, Title(shade * 0x010101), 320, 240);
            Assert.Equal(CoverQuality.Temporary, strategy.Quality);
        }
    }
}

public sealed class CoverHistoryTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("gamepad-cover-").FullName;
    private readonly GameDescriptor _game = new() { Id = "a123" };
    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public void OnlyStableCaptureStopsRetriesAndUpgradePreservesOldImageUntilSuccess()
    {
        var history = new GameHistory(_root);
        Assert.False(history.NeedsCoverCapture(_game, true, 1));
        Assert.True(history.NeedsCoverCapture(_game, false, 1));
        history.SaveCapturedCover(_game, new(CoverQuality.Temporary, [1]), 1);
        history = new GameHistory(_root);
        Assert.True(history.NeedsCoverCapture(_game, false, 1));
        Assert.Equal(1, File.ReadAllBytes(history.Cover(_game)!).Single());
        history.SaveCapturedCover(_game, new(CoverQuality.Stable, [2]), 1);
        history = new GameHistory(_root);
        Assert.False(history.NeedsCoverCapture(_game, false, 1));
        Assert.True(history.NeedsCoverCapture(_game, false, 2));
        history.SaveCapturedCover(_game, new(CoverQuality.Temporary, [3]), 2);
        Assert.Equal(2, File.ReadAllBytes(history.Cover(_game)!).Single());
        Assert.True(history.NeedsCoverCapture(_game, false, 2));
        history.SaveCapturedCover(_game, new(CoverQuality.Stable, [4]), 2);
        history = new GameHistory(_root);
        Assert.False(history.NeedsCoverCapture(_game, false, 2));
        Assert.Equal(4, File.ReadAllBytes(history.Cover(_game)!).Single());
    }

    [Fact]
    public void FailedHistoryWriteLeavesCoverEligibleForRetry()
    {
        var history = new GameHistory(_root);
        Directory.CreateDirectory(Path.Combine(_root, "history.json"));
        var failure = Record.Exception(() =>
            history.SaveCapturedCover(_game, new(CoverQuality.Stable, [1]), 1));
        Assert.True(failure is IOException or UnauthorizedAccessException);
        Assert.True(history.NeedsCoverCapture(_game, false, 1));
    }

    [Fact]
    public void MissingOrReplacedFileDoesNotInheritSuccessfulVersion()
    {
        var history = new GameHistory(_root);
        history.SaveCapturedCover(_game, new(CoverQuality.Stable, [1]), 1);
        var path = history.FixedImage(_game.Id);
        File.Delete(path);
        Assert.True(history.NeedsCoverCapture(_game, false, 1));
        File.WriteAllBytes(path, [2]);
        Assert.True(history.NeedsCoverCapture(_game, false, 1));
    }

    [Fact]
    public void ClearingAutomaticCoverResetsStrategyWithoutAffectingPlayOrFavorite()
    {
        var history = new GameHistory(_root);
        history.Played(_game.Id);
        history.SetFavorite(_game.Id, true);
        history.SaveCapturedCover(_game, new(CoverQuality.Stable, [1]), 1);
        history.ClearCover(_game);
        var loaded = new GameHistory(_root);
        Assert.Null(loaded.Cover(_game));
        Assert.False(File.Exists(loaded.FixedImage(_game.Id)));
        Assert.True(loaded.NeedsCoverCapture(_game, false, 1));
        Assert.False(loaded.NeedsCoverCapture(_game, true, 1));
        Assert.NotNull(loaded.LastPlayed(_game.Id));
        Assert.NotNull(loaded.FavoritedAt(_game.Id));
        loaded.SaveCapturedCover(_game, new(CoverQuality.Stable, [2]), 1);
        Assert.NotNull(loaded.Cover(_game));
        Assert.False(loaded.NeedsCoverCapture(_game, false, 1));
    }

    [Fact]
    public void ClearingManualCoverPreservesOriginalAndDoesNotRevealOldCache()
    {
        var history = new GameHistory(_root);
        history.SaveCapturedCover(_game, new(CoverQuality.Stable, [1]), 1);
        var path = Path.Combine(_root, "custom.png");
        File.WriteAllBytes(path, [2]);
        history.SetCover(_game.Id, path);
        history.ClearCover(_game);
        var loaded = new GameHistory(_root);
        Assert.Null(loaded.Cover(_game));
        Assert.True(loaded.NeedsCoverCapture(_game, false, 1));
        Assert.Equal(2, File.ReadAllBytes(path).Single());
        loaded.SaveCapturedCover(_game, new(CoverQuality.Temporary, [3]), 1);
        Assert.Equal(3, File.ReadAllBytes(loaded.Cover(_game)!).Single());
        loaded.SetCover(_game.Id, path);
        Assert.Equal(path, loaded.Cover(_game));
    }

    [Fact]
    public void ClearingConfiguredCoverOnlyIgnoresThatPath()
    {
        var history = new GameHistory(_root);
        _game.MainImagePath = Path.Combine(_root, "configured.png");
        File.WriteAllBytes(_game.MainImagePath, [1]);
        history.ClearCover(_game);
        var loaded = new GameHistory(_root);
        Assert.Null(loaded.Cover(_game));
        Assert.True(File.Exists(_game.MainImagePath));
        Assert.True(loaded.NeedsCoverCapture(_game, false, 1));
        _game.MainImagePath = Path.Combine(_root, "new.png");
        File.WriteAllBytes(_game.MainImagePath, [2]);
        Assert.Equal(_game.MainImagePath, loaded.Cover(_game));
    }

    [Fact]
    public void ClearingFailsSafelyIfHistoryCannotBeWritten()
    {
        var history = new GameHistory(_root);
        var path = Path.Combine(_root, "custom.png");
        File.WriteAllBytes(path, [2]);
        history.SetCover(_game.Id, path);
        var file = Path.Combine(_root, "history.json");
        File.Delete(file);
        Directory.CreateDirectory(file);
        var failure = Record.Exception(() => history.ClearCover(_game));
        Assert.True(failure is IOException or UnauthorizedAccessException);
        Assert.Equal(path, history.Cover(_game));
    }

    [Fact]
    public void LegacyImagesAreProvisionalButUserImagesBlockCapture()
    {
        File.WriteAllText(Path.Combine(_root, "history.json"), """{"a123":{"LastPlayed":"2026-01-01"}}""");
        var history = new GameHistory(_root);
        var path = history.FixedImage(_game.Id);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, [1]);
        Assert.True(history.NeedsCoverCapture(_game, false, 1));
        var manual = Path.Combine(_root, "user.png");
        File.WriteAllBytes(manual, [2]);
        _game.MainImagePath = manual;
        Assert.False(history.NeedsCoverCapture(_game, false, 1));
        _game.MainImagePath = "";
        history.SetCover(_game.Id, manual);
        Assert.False(history.NeedsCoverCapture(_game, false, 1));
        history.SaveCapturedCover(_game, new(CoverQuality.Stable, [3]), 1);
        Assert.Equal(1, File.ReadAllBytes(path).Single());
    }
}
