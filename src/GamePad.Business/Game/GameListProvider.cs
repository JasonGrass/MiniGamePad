using GamePad.Business.Config;
using GamePad.Foundation;
using Serilog;

namespace GamePad.Business.Game;

public sealed class GameListProvider(GamePadConfigProvider settings, GameHistory history)
{
    private readonly GameListLoader _loader = new(AppBasePath.GetAppDataFolder());

    public Task<List<LibraryGame>> Cached() => Task.Run(() =>
        _loader.Cached(settings.Current, settings.Loader.ReadExistingGames()));

    public Task<ScanResult> Scan(CancellationToken token, bool force = false)
    {
        var config = settings.Current;
        return Task.Run(() =>
        {
            var scan = _loader.Scan(config, settings.Loader.ReadExistingGames(), token, force);
            if (config.Mesen() is { } sim)
            {
                try { history.ImportExistingCovers(scan.Games, sim, token); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Log.Warning(ex, "Cannot import old Mesen screenshots");
                }
            }
            return scan;
        }, token);
    }
}
