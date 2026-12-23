using System.Diagnostics;
using System.Text.Json;
using GamePad.Business.Models;

namespace GamePad.Business;

public static class Mesen
{
    public static string DataFolder(string exe)
    {
        var folder = Path.GetDirectoryName(exe);
        if (!string.IsNullOrEmpty(folder) && File.Exists(Path.Combine(folder, "settings.json")))
            return folder;
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Mesen2");
    }

    public static string RecentFolder(GameSimulator simulator) =>
        string.IsNullOrWhiteSpace(simulator.StateCacheFolder)
            ? Path.Combine(DataFolder(simulator.FilePath), "RecentGames")
            : simulator.StateCacheFolder;

    public static bool AutoPatches(string exe)
    {
        try
        {
            var path = Path.Combine(DataFolder(exe), "settings.json");
            if (File.Exists(path))
            {
                using var json = JsonDocument.Parse(File.ReadAllText(path), new() { AllowTrailingCommas = true });
                if (json.RootElement.TryGetProperty("Preferences", out var prefs)
                    && prefs.TryGetProperty("AutoLoadPatches", out var auto))
                    return auto.GetBoolean();
            }
        }
        catch (Exception e) when (e is IOException or JsonException or InvalidOperationException or UnauthorizedAccessException) { }
        return true; // Keep potential variants separate when the setting is unknown.
    }

    public static string[] Discover(string current, IEnumerable<string> folders)
    {
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (File.Exists(current)) candidates.Add(current);
        string[] roots = [
            AppContext.BaseDirectory,
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
            ..folders
        ];
        foreach (var root in roots.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var locations = Directory.EnumerateDirectories(root, "Mesen*", new EnumerationOptions
                {
                    IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint
                }).Prepend(root);
                foreach (var dir in locations)
                    foreach (var name in new[] { "Mesen.exe", "Mesen2.exe" })
                    {
                        var path = Path.Combine(dir, name);
                        if (File.Exists(path)) candidates.Add(path);
                    }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return candidates.ToArray();
    }

    public static ProcessStartInfo BuildStart(GameSimulator sim, string rom, bool resume)
    {
        var start = new ProcessStartInfo(sim.FilePath) { UseShellExecute = false };
        var args = start.ArgumentList;
        args.Add(rom);
        if (sim.Fullscreen) args.Add("--fullscreen");
        args.Add("--audio.enableAudio=" + (sim.EnableAudio ? "true" : "false"));
        args.Add("--video.aspectRatio=" + sim.AspectRatio);
        args.Add("--preferences.alwaysOnTop=" + (sim.AlwaysOnTop ? "true" : "false"));
        if (resume) args.Add("--loadLastSession");

        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "fullscreen", "loadLastSession", "audio.enableAudio",
            "video.aspectRatio", "preferences.alwaysOnTop"
        };
        // One switch per line keeps paths with spaces intact, without invoking a shell.
        foreach (var arg in sim.ExtraArguments.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var key = arg.Split('=', 2)[0];
            if (!key.StartsWith("--") || key.Length <= 2 || key.Any(char.IsWhiteSpace)
                || key[2] == '-' || arg.Contains('\0'))
                throw new ArgumentException("每行填写一个以 -- 开头的选项，例如 --doNotSaveSettings。");
            if (!keys.Add(key[2..]))
                throw new ArgumentException($"参数 {key} 重复或已由启动器管理。");
            args.Add(arg);
        }
        return start;
    }
}
