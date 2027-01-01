using System.Text.Json;
using GamePad.Business.Config;

namespace GamePad.Business.Game;

public sealed record FavoriteBackup(Guid Id, string Name, DateTime CreatedUtc, int? Count)
{
    public bool IsValid => Count.HasValue;
    public DateTime CreatedLocal => CreatedUtc.ToLocalTime();
}

public sealed record FavoriteRestore(int Added, int Removed, Action Apply);

public sealed class FavoriteBackups(GamePadConfigProvider settings, GameHistory history)
{
    private sealed record Snapshot(int Version, string Name, DateTime CreatedUtc, int Count, Dictionary<string, DateTime> Favorites);

    private readonly string _folder = Path.Combine(settings.DataDirectory, "backups", "favorites");
    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        AllowDuplicateProperties = false,
        RespectRequiredConstructorParameters = true
    };

    private string FilePath(Guid id) => Path.Combine(_folder, $"{id:N}.json");

    public FavoriteBackup Create(string name)
    {
        var now = DateTime.UtcNow;
        name = string.IsNullOrWhiteSpace(name) ? now.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : name.Trim();
        var favorites = history.Favorites();
        var data = new Snapshot(1, name, now, favorites.Count, favorites);
        var id = Guid.NewGuid();
        AtomicFile.Write(FilePath(id), JsonSerializer.Serialize(data));
        return new(id, name, now, data.Favorites.Count);
    }

    private Snapshot Read(Guid id)
    {
        try
        {
            using var file = File.OpenRead(FilePath(id));
            var data = JsonSerializer.Deserialize<Snapshot>(file, ReadOptions);
            if (data is not { Version: 1, Favorites: not null } || string.IsNullOrWhiteSpace(data.Name)
                || data.Count != data.Favorites.Count
                || data.CreatedUtc.Kind != DateTimeKind.Utc || data.CreatedUtc == default
                || data.Favorites.Any(pair => string.IsNullOrWhiteSpace(pair.Key)
                    || pair.Value.Kind != DateTimeKind.Utc || pair.Value == default))
                throw new InvalidDataException("备份数据无效或版本不受支持。");
            return data;
        }
        catch (JsonException ex) { throw new InvalidDataException("无法读取收藏备份。", ex); }
    }

    public List<FavoriteBackup> List()
    {
        var backups = new List<FavoriteBackup>();
        if (!Directory.Exists(_folder)) return backups;
        foreach (var file in new DirectoryInfo(_folder).EnumerateFiles("*.json"))
        {
            if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(file.Name), "N", out var id)) continue;
            try
            {
                var data = Read(id);
                backups.Add(new(id, data.Name, data.CreatedUtc, data.Favorites.Count));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                // An unreadable backup must not prevent access to the others.
                backups.Add(new(id, file.Name, file.LastWriteTimeUtc, null));
            }
        }
        return backups.OrderByDescending(item => item.CreatedUtc).ToList();
    }

    public FavoriteRestore PrepareRestore(Guid id, bool merge)
    {
        EnsureUnlocked();
        var current = history.Favorites();
        var next = Read(id).Favorites;
        int added = next.Keys.Except(current.Keys).Count();
        if (merge)
            foreach (var (key, time) in current) next[key] = time;
        int removed = merge ? 0 : current.Keys.Except(next.Keys).Count();

        // Commit exactly what was previewed, even if the backup file changes during confirmation.
        return new(added, removed, () =>
        {
            EnsureUnlocked();
            history.RestoreFavorites(next);
        });
    }

    public void Delete(Guid id)
    {
        EnsureUnlocked();
        File.Delete(FilePath(id));
    }

    private void EnsureUnlocked()
    {
        if (settings.Error != null) throw new InvalidOperationException(settings.Error);
        if (settings.Current.LibraryLocked) throw new InvalidOperationException("请先解除锁定并保存设置。");
    }
}
