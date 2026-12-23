using System.Security.Cryptography;
using System.Text.Json;
using GamePad.Business.Config;
using GamePad.Business.Models;
using Serilog;

namespace GamePad.Business.Game;

public sealed record IndexedFile(string Path, long Size, long Modified, string Hash, string? Patch,
    long PatchSize = 0, long PatchModified = 0);
public sealed record LibraryGame(GameDescriptor Game, string[] Sources, string? Patch);
public sealed record ScanResult(List<LibraryGame> Games, int Unavailable, int Hashed);

public sealed class GameListLoader(string directory)
{
    private readonly string _index = Path.Combine(directory, "cache", "index.json");
    private readonly StringComparer _paths = StringComparer.OrdinalIgnoreCase;

    public List<LibraryGame> Cached(GamePadConfig config, IEnumerable<GameDescriptor> existing)
    {
        var cached = ReadIndex();
        return Group(cached.Where(f => config.GameFolders.Any(root => Contains(config, root, f.Path))), existing);
    }

    private static bool Contains(GamePadConfig config, string root, string file)
    {
        if (!Path.IsPathFullyQualified(root)) return false;
        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        if (!config.Recursive(root))
            return string.Equals(Path.GetDirectoryName(file), path, StringComparison.OrdinalIgnoreCase);
        return file.StartsWith(Path.EndsInDirectorySeparator(path) ? path : path + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase);
    }

    private List<IndexedFile> ReadIndex()
    {
        try
        {
            if (File.Exists(_index))
            {
                var files = JsonSerializer.Deserialize<List<IndexedFile>>(File.ReadAllText(_index));
                if (files != null && files.All(f => f != null && Path.IsPathFullyQualified(f.Path)
                    && f.Hash is { Length: 64 } && f.Hash.All(Uri.IsHexDigit)))
                    return files;
            }
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            Log.Warning(e, "Rebuilding game index");
        }
        return [];
    }

    public ScanResult Scan(GamePadConfig config, IEnumerable<GameDescriptor> existing,
        CancellationToken token = default, bool force = false)
    {
        var old = ReadIndex();
        var byPath = new Dictionary<string, IndexedFile>(_paths);
        foreach (var entry in old) byPath[entry.Path] = entry;
        var files = new Dictionary<string, IndexedFile>(_paths);
        int unavailable = 0, hashed = 0;
        var legacy = existing.ToArray();
        var hidden = legacy.Where(IsHelper).Select(x => Normalize(x.FilePath)).ToHashSet(_paths);
        bool patches = Mesen.AutoPatches(config.Mesen()?.FilePath ?? "");
        foreach (var root in config.GameFolders)
        {
            token.ThrowIfCancellationRequested();
            if (!Directory.Exists(root)) { unavailable++; continue; }
            try
            {
                var options = new EnumerationOptions
                {
                    RecurseSubdirectories = config.Recursive(root),
                    AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System,
                    IgnoreInaccessible = true, MatchCasing = MatchCasing.CaseInsensitive
                };
                foreach (var path in Directory.EnumerateFiles(Path.GetFullPath(root), "*.nes", options))
                {
                    token.ThrowIfCancellationRequested();
                    if (files.ContainsKey(path) || hidden.Contains(path)) continue;
                    try
                    {
                        var info = new FileInfo(path);
                        var patch = patches ? FindPatch(path) : null;
                        var patchInfo = patch == null ? null : new FileInfo(patch);
                        var patchSize = patchInfo?.Length ?? 0;
                        var patchModified = patchInfo?.LastWriteTimeUtc.Ticks ?? 0;
                        if (!force && byPath.TryGetValue(path, out var saved)
                            && saved.Patch == patch && saved.PatchSize == patchSize
                            && saved.PatchModified == patchModified && saved.Size == info.Length &&
                            saved.Modified == info.LastWriteTimeUtc.Ticks)
                        {
                            files.Add(path, saved);
                            continue;
                        }
                        var size = info.Length;
                        var modified = info.LastWriteTimeUtc.Ticks;
                        var digest = Fingerprint(path, patch);
                        hashed++;
                        files.Add(path, new(path, size, modified, digest, patch, patchSize, patchModified));
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        unavailable++;
                        Log.Warning(ex, "Cannot index {Path}", path);
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                unavailable++;
                Log.Warning(ex, "Cannot scan {Path}", root);
            }
        }
        token.ThrowIfCancellationRequested();
        var updated = files.Values.ToList();
        if (!updated.SequenceEqual(old))
            AtomicFile.Write(_index, JsonSerializer.Serialize(updated));
        return new(Group(updated, legacy), unavailable, hashed);
    }

    public static string? FindPatch(string path) =>
        new[] { ".ips", ".ups", ".bps" }.Select(ext => Path.ChangeExtension(path, ext)).FirstOrDefault(File.Exists);

    public static string Fingerprint(string file, string? patch)
    {
        using var stream = File.OpenRead(file);
        var digest = SHA256.HashData(stream);
        if (patch == null) return Convert.ToHexString(digest);
        using var overlay = File.OpenRead(patch);
        return Convert.ToHexString(SHA256.HashData(digest.Concat(SHA256.HashData(overlay)).ToArray()));
    }

    private static string Normalize(string path) => path.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);

    private static bool IsHelper(GameDescriptor game) => game.Id == "mesen_exit" || game.Name == "mesen_exit";

    private List<LibraryGame> Group(IEnumerable<IndexedFile> files, IEnumerable<GameDescriptor> existing)
    {
        var metadata = existing.Where(g => !IsHelper(g) && !string.IsNullOrEmpty(g.FilePath))
            .GroupBy(g => Normalize(g.FilePath), _paths).ToDictionary(g => g.Key, g => g.First(), _paths);
        var result = new List<LibraryGame>();
        foreach (var group in files.GroupBy(f => f.Hash))
        {
            var first = group.First();
            var sources = group.Select(f => f.Path).ToArray();
            var matches = sources.Where(metadata.ContainsKey).Select(p => metadata[p]).ToArray();
            var original = matches.FirstOrDefault();
            var cover = matches.FirstOrDefault(g => !string.IsNullOrWhiteSpace(g.MainImagePath));
            var game = new GameDescriptor
            {
                Id = group.Key, FilePath = first.Path, Simulator = GameSimulatorType.Mesen,
                Name = string.IsNullOrWhiteSpace(original?.Name) ? Path.GetFileNameWithoutExtension(first.Path) : original.Name,
                Labels = matches.SelectMany(g => g.Labels).Distinct().ToList(),
                Description = original?.Description ?? "",
                MainImagePath = cover == null ? "" : Path.Combine(Path.GetDirectoryName(Normalize(cover.FilePath))!, cover.MainImagePath)
            };
            result.Add(new(game, sources, first.Patch));
        }
        return result.OrderBy(g => g.Game.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }
}
