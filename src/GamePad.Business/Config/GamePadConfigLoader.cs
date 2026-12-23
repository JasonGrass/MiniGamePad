using GamePad.Business.Game;
using Tomlet;
using Tomlet.Models;

namespace GamePad.Business.Config;

public sealed class GamePadConfigLoader(string directory)
{
    private readonly string _configPath = Path.Combine(directory, "gamepad.toml");
    private string _original = "";

    public GamePadConfig Load()
    {
        _original = File.Exists(_configPath) ? File.ReadAllText(_configPath) : "";
        return TomletMain.To<GamePadConfig>(_original);
    }

    public IEnumerable<Models.GameDescriptor> ReadExistingGames()
    {
        // Early versions documented [[Games]] in gamepad.toml. Later versions wrote a separate list.
        var list = Path.Combine(directory, "game_list.toml");
        var fromConfig = TomletMain.To<GameListConfig>(_original).Games;
        return File.Exists(list)
            ? fromConfig.Concat(TomletMain.To<GameListConfig>(File.ReadAllText(list)).Games)
            : fromConfig;
    }

    public void Save(GamePadConfig config)
    {
        var current = File.Exists(_configPath) ? File.ReadAllText(_configPath) : "";
        if (_original != current)
            throw new IOException("配置已被其他程序修改，请重启应用后再保存。");

        var doc = new TomlParser().Parse(current);
        var updates = TomletMain.DocumentFrom(config);
        // Keep unknown fields and legacy game definitions when editing a simulator.
        if (doc.TryGetValue("Simulators", out var old) && old is TomlArray previous)
        {
            var next = updates.GetArray("Simulators");
            for (int i = 0; i < Math.Min(previous.Count, next.Count); i++)
                if (previous[i] is TomlTable source && next[i] is TomlTable target)
                    foreach (var pair in source)
                        target.Entries.TryAdd(pair.Key, pair.Value);
        }
        foreach (var pair in updates)
            doc.Entries[pair.Key] = pair.Value;
        var text = doc.SerializedValue;
        TomletMain.To<GamePadConfig>(text);
        if (File.Exists(_configPath) && !File.Exists(_configPath + ".bak"))
            File.Copy(_configPath, _configPath + ".bak");
        AtomicFile.Write(_configPath, text);
        _original = text;
    }
}
