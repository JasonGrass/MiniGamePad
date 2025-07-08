using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GamePad.Business.Models;
using GamePad.Foundation;
using Serilog;
using Tomlet;

namespace GamePad.Business.Config;

public class GamePadConfigLoader
{
    public async Task<GamePadConfig> Load()
    {
        var file = GetConfigFile();
        var config = TomletMain.To<GamePadConfig>(await File.ReadAllTextAsync(file));

        Log.Information("[Config] loaded gamepad config");
        Log.Information(
            "[Config] simulators: {simulators}",
            string.Join(";", config.Simulators.Select(s => s.SimulatorName))
        );

        foreach (var simulator in config.Simulators)
        {
            Log.Information(
                "[Config] load simulator. {name} {path}",
                simulator.SimulatorName,
                simulator.FilePath
            );
        }

        return config;
    }

    private string GetConfigFile()
    {
        var folder = AppBasePath.GetAppDataFolder();

        var file = Path.Combine(folder, "gamepad.toml");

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
            new GamePadConfig()
            {
                Simulators = new List<GameSimulator>()
                {
                    new GameSimulator()
                    {
                        SimulatorName = "demo-simulator",
                        FilePath = "path/to/simulator.exe",
                        SimulatorType = GameSimulatorType.None,
                    },
                },
            }
        );

        File.WriteAllText(file, tomlString);
    }
}
