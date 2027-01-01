using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using GamePad.Business.Models;
using GamePad.Foundation;
using Serilog;

namespace GamePad.Business.Game;

public sealed record GameProfile
{
    public string? Cover { get; set; }
    public bool CoverCleared { get; set; }
    public string? IgnoredConfigCover { get; set; }
    public int? CoverStrategyVersion { get; set; }
    public string? CoverHash { get; set; }
    public string? OriginalRom { get; set; }
    public bool Isolated { get; set; }
    public DateTime? LastPlayed { get; set; }
    public DateTime? FavoritedAt { get; set; }
}

public sealed record LaunchTarget(string Rom, string? Patch, string Archive, bool Isolated, RecentSession? Session);

public sealed class GameHistory
{
    private readonly string _root;
    private readonly string _file;
    private ConcurrentDictionary<string, GameProfile> _profiles;
    private readonly ConcurrentDictionary<string, string> _owners = new(StringComparer.OrdinalIgnoreCase);
    public string? Error { get; }

    public GameHistory() : this(AppBasePath.GetAppDataFolder()) { }

    public GameHistory(string root)
    {
        _root = root;
        _file = Path.Combine(root, "history.json");
        _profiles = new();
        if (!File.Exists(_file)) return;
        try
        {
            var data = JsonSerializer.Deserialize<Dictionary<string, GameProfile>>(File.ReadAllText(_file));
            if (data == null || data.Values.Any(p => p == null)) throw new JsonException();
            _profiles = new(data);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            Error = "无法读取 history.json。为保护进度，请修复该文件后重启。";
            return;
        }
        foreach (var (id, profile) in _profiles)
            if (profile.OriginalRom != null && !profile.Isolated)
                _owners[Path.GetFileNameWithoutExtension(profile.OriginalRom)] = id;
    }

    public string FixedImage(string id) => Path.Combine(_root, "cache", "covers", id + ".png");

    public void ImportExistingCovers(IEnumerable<LibraryGame> entries, GameSimulator sim, CancellationToken token)
    {
        // Import once as a temporary cover. Only a successful fresh launch can certify it.
        var folder = Mesen.RecentFolder(sim);
        if (!Directory.Exists(folder)) return;
        var archives = Directory.EnumerateFiles(folder, "*.rgd")
            .Select(Path.GetFileNameWithoutExtension).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var item in entries)
        {
            token.ThrowIfCancellationRequested();
            if (!item.Sources.Any(p => archives.Contains(Path.GetFileNameWithoutExtension(p)))
                || LastPlayed(item.Game.Id) != null || _profiles.GetValueOrDefault(item.Game.Id)?.CoverCleared == true
                || Cover(item.Game) != null) continue;
            var target = Resolve(item, sim);
            if (target.Session != null)
                RecentSession.Read(target.Archive, FixedImage(item.Game.Id), target.Rom);
        }
    }

    public string? UserCover(GameDescriptor game)
    {
        var profile = _profiles.GetValueOrDefault(game.Id);
        if (File.Exists(profile?.Cover)) return profile.Cover;
        if (string.Equals(profile?.IgnoredConfigCover, game.MainImagePath, StringComparison.OrdinalIgnoreCase)) return null;
        return File.Exists(game.MainImagePath) ? game.MainImagePath : null;
    }

    public string? Cover(GameDescriptor game)
    {
        if (UserCover(game) is { } manual) return manual;
        if (_profiles.GetValueOrDefault(game.Id)?.CoverCleared == true) return null;
        var path = FixedImage(game.Id);
        return File.Exists(path) ? path : null;
    }

    public bool NeedsCoverCapture(GameDescriptor game, bool resume, int version)
    {
        if (resume || UserCover(game) != null) return false;
        var profile = _profiles.GetValueOrDefault(game.Id);
        if (profile?.CoverStrategyVersion != version || profile.CoverHash == null) return true;
        // The cache can be cleared or repopulated from a save independently of history.json.
        try
        {
            using var file = File.OpenRead(FixedImage(game.Id));
            return Convert.ToHexString(SHA256.HashData(file)) != profile.CoverHash;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return true; }
    }

    public void SaveCapturedCover(GameDescriptor game, CoverCaptureResult result, int version)
    {
        if (result.Quality == CoverQuality.Failed || result.Png.Length == 0 || UserCover(game) != null) return;
        var path = FixedImage(game.Id);
        bool stable = result.Quality == CoverQuality.Stable;
        if (!stable && Cover(game) != null) return;
        AtomicFile.Write(path, result.Png);
        var profile = Profile(game.Id);
        profile.CoverCleared = false;
        profile.CoverStrategyVersion = stable ? version : null;
        profile.CoverHash = stable ? Convert.ToHexString(SHA256.HashData(result.Png)) : null;
        try { Save(); }
        catch
        {
            // The image was replaced, but its certification was not persisted.
            profile.CoverStrategyVersion = null;
            profile.CoverHash = null;
            throw;
        }
    }

    public void ClearCover(GameDescriptor game)
    {
        var previous = Profile(game.Id);
        bool automatic = UserCover(game) == null;
        // Keep the user's files and game_list.toml intact. A new configured path still takes effect.
        _profiles[game.Id] = previous with
        {
            Cover = null,
            IgnoredConfigCover = File.Exists(game.MainImagePath) ? game.MainImagePath : previous.IgnoredConfigCover,
            CoverCleared = true,
            CoverStrategyVersion = null,
            CoverHash = null
        };
        try { Save(); }
        catch
        {
            _profiles[game.Id] = previous;
            throw;
        }

        // Only delete our own automatic cache. A locked file stays hidden until recapture.
        if (!automatic) return;
        try { File.Delete(FixedImage(game.Id)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warning(ex, "Cannot remove cached cover for {GameId}", game.Id);
        }
    }

    public void SetCover(string id, string? path)
    {
        Profile(id).Cover = path;
        Save();
    }

    public DateTime? LastPlayed(string id) => _profiles.GetValueOrDefault(id)?.LastPlayed;

    public DateTime? FavoritedAt(string id) => _profiles.GetValueOrDefault(id)?.FavoritedAt;

    internal Dictionary<string, DateTime> Favorites()
    {
        if (Error != null) throw new IOException(Error);
        return _profiles.Where(pair => pair.Value.FavoritedAt.HasValue)
            .ToDictionary(pair => pair.Key, pair => pair.Value.FavoritedAt!.Value);
    }

    internal void RestoreFavorites(IReadOnlyDictionary<string, DateTime> favorites)
    {
        // Publish the new profiles only after the entire history has been safely written.
        var next = new ConcurrentDictionary<string, GameProfile>(_profiles);
        foreach (var (id, profile) in _profiles)
            if (profile.FavoritedAt.HasValue && !favorites.ContainsKey(id))
                next[id] = profile with { FavoritedAt = null };
        foreach (var (id, time) in favorites)
            next[id] = (next.GetValueOrDefault(id) ?? new GameProfile()) with { FavoritedAt = time };
        Save(next);
        _profiles = next;
    }

    public void SetFavorite(string id, bool favorite)
    {
        var profile = Profile(id);
        var previous = profile.FavoritedAt;
        profile.FavoritedAt = favorite ? DateTime.UtcNow : null;
        try { Save(); }
        catch
        {
            profile.FavoritedAt = previous;
            throw;
        }
    }

    private GameProfile Profile(string id)
    {
        if (!_profiles.TryGetValue(id, out var profile))
            _profiles[id] = profile = new();
        return profile;
    }

    private void Save(ConcurrentDictionary<string, GameProfile>? profiles = null)
    {
        if (Error != null) throw new IOException(Error);
        AtomicFile.Write(_file, JsonSerializer.Serialize(profiles ?? _profiles));
    }

    public LaunchTarget Resolve(LibraryGame item, GameSimulator sim, bool preview = false)
    {
        var id = item.Game.Id;
        var profile = _profiles.GetValueOrDefault(id);
        var original = profile?.OriginalRom;
        var folder = Mesen.RecentFolder(sim);
        string Archive(string path) => Path.Combine(folder, Path.GetFileNameWithoutExtension(path) + ".rgd");
        var file = item.Sources.FirstOrDefault(p => string.Equals(p, original, StringComparison.OrdinalIgnoreCase))
            ?? item.Sources.FirstOrDefault(p => File.Exists(Archive(p)) && RecentSession.Read(Archive(p), expectedRom: p) != null)
            ?? item.Game.FilePath;
        var patch = item.Patch == null ? null : GameListLoader.FindPatch(file);
        var stem = Path.GetFileNameWithoutExtension(file);
        var archive = Archive(file);
        var prior = RecentSession.Read(archive);
        // Mesen names save files by basename even when two different directories were scanned.
        var isolate = profile?.Isolated == true
            || (_owners.TryGetValue(stem, out var owner) && owner != id)
            || (File.Exists(archive) && !Matches(prior, file, patch));
        if (isolate)
        {
            var runtime = Path.Combine(_root, "roms", "gp-" + id + ".nes");
            archive = Path.Combine(folder, Path.GetFileNameWithoutExtension(runtime) + ".rgd");
            prior = RecentSession.Read(archive);
            var isolatedPatch = patch == null ? null : Path.ChangeExtension(runtime, Path.GetExtension(patch));
            var session = Matches(prior, runtime, isolatedPatch) ? prior : null;
            return new(runtime, isolatedPatch, archive, true, WithPreview(session, archive, id, preview));
        }
        return new(file, patch, archive, false, WithPreview(prior, archive, id, preview));
    }

    private static bool Matches(RecentSession? session, string path, string? patch) =>
        session != null && string.Equals(session.Rom, path, StringComparison.OrdinalIgnoreCase)
        && string.Equals(session.Patch, patch ?? "", StringComparison.OrdinalIgnoreCase);

    private RecentSession? WithPreview(RecentSession? session, string archive, string id, bool preview) =>
        session == null || !preview ? session :
        RecentSession.Read(archive, Path.Combine(_root, "cache", "recent", id + ".png"), session.Rom);

    public void Prepare(LibraryGame item, LaunchTarget target)
    {
        if (Error != null) throw new IOException(Error);
        if (File.Exists(target.Archive) && target.Session == null)
            throw new IOException("已有进度归属不明，已停止启动以保护存档。");
        var id = item.Game.Id;
        if (target.Isolated)
        {
            if (GameListLoader.Fingerprint(item.Game.FilePath, item.Patch) != id)
                throw new IOException("游戏内容已更改，请刷新游戏库后重试。");
            // Copies live outside the disposable index. Mesen stores their absolute paths in .rgd.
            if (!File.Exists(target.Rom)) AtomicFile.Write(target.Rom, File.ReadAllBytes(item.Game.FilePath));
            if (target.Patch != null && !File.Exists(target.Patch))
                AtomicFile.Write(target.Patch, File.ReadAllBytes(item.Patch!));
        }
        if (GameListLoader.Fingerprint(target.Rom, target.Patch) != id)
            throw new IOException("游戏内容已更改，请刷新游戏库后重试。");
        var profile = Profile(id);
        profile.Isolated = target.Isolated;
        profile.OriginalRom = target.Isolated ? item.Game.FilePath : target.Rom;
        if (!target.Isolated) _owners[Path.GetFileNameWithoutExtension(target.Rom)] = id;
        Save();
    }

    public void Played(string id)
    {
        Profile(id).LastPlayed = DateTime.UtcNow;
        Save();
    }
}
