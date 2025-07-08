using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using GamePad.Business.Config;
using GamePad.Business.Models;
using GamePad.Foundation;
using Serilog;
using Tomlet;

namespace GamePad.Business.Game;

public class GameListLoader
{
    public async Task<GameListConfig> Load()
    {
        var file = GetGameListFile();
        var config = TomletMain.To<GameListConfig>(await File.ReadAllTextAsync(file));

        Log.Information("[Config] loaded game list config");
        Log.Information(
            "[Config] games: {games}",
            string.Join(";", config.Games.Select(g => g.Name))
        );

        var games = MergeGame(BuildFromFiles(), config.Games);

        config.Games = games;

        SaveGames(games);

        return config;
    }

    private IList<GameDescriptor> MergeGame(
        IList<GameDescriptor> fromFiles,
        IList<GameDescriptor> fromConfig
    )
    {
        var list = fromConfig.ToList();
        foreach (var fromFile in fromFiles)
        {
            var game = fromConfig.FirstOrDefault(g => g.FilePath == fromFile.FilePath);
            if (game != null)
            {
                // 配置文件中已经存在该游戏
                continue;
            }

            // 如果配置文件中不存在该游戏，则添加到配置文件中

            list.Add(fromFile);
        }

        return list;
    }

    private IList<GameDescriptor> BuildFromFiles()
    {
        var files = GetNesFiles().ToList();

        return files
            .Select(f =>
            {
                var id = BitConverter
                    .ToString(MD5.HashData(Encoding.UTF8.GetBytes(f)))
                    .ToLowerInvariant();
                return new GameDescriptor()
                {
                    Id = id,
                    Name = Path.GetFileNameWithoutExtension(f),
                    Description = Path.GetFileNameWithoutExtension(f),
                    Simulator = GameSimulatorType.Mesen,
                    FilePath = f,
                };
            })
            .ToList();
    }

    private IEnumerable<string> GetNesFiles()
    {
        var config = AppContainer.GetService<GamePadConfigProvider>().GetConfig();

        var folders = config.GameFolders;

        foreach (var folder in folders)
        {
            if (!Directory.Exists(folder))
            {
                Log.Information("游戏文件夹不存在 {folder}", folder);
                continue;
            }

            var files = Directory.GetFiles(folder, "*.nes", SearchOption.TopDirectoryOnly);

            foreach (var file in files)
            {
                yield return file;
            }
        }
    }

    private string GetGameListFile()
    {
        var folder = AppBasePath.GetAppDataFolder();

        var file = Path.Combine(folder, "game_list.toml");

        if (!File.Exists(file))
        {
            BuildDemoConfig(file);
        }

        return file;
    }

    private void BuildDemoConfig(string file)
    {
        Log.Information("[Config] build demo config");

        string tomlString = TomletMain.TomlStringFrom(
            new GameListConfig()
            {
                Games = new List<GameDescriptor>()
                {
                    new GameDescriptor()
                    {
                        Id = "demo",
                        Name = "Demo Game",
                        Description = "This is a demo game for testing purposes.",
                        MainImagePath = "path/to/demo.jpg(相对路径相对于FilePath)",
                        Labels = new List<string> { "Demo", "Test" },
                        FilePath = "path/to/demo.exe",
                    },
                },
            }
        );

        File.WriteAllText(file, tomlString);
    }

    private void SaveGames(IList<GameDescriptor> descriptors)
    {
        var file = GetGameListFile();

        string tomlString = TomletMain.TomlStringFrom(new GameListConfig() { Games = descriptors });

        File.WriteAllText(file, tomlString);
    }
}
