using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GamePad.Business.Config;
using GamePad.Business.Models;
using GamePad.Foundation;
using Serilog;

namespace GamePad.Business;

public class GameRunner
{
    public void StartGame(GameDescriptor descriptor, bool loadLastSession)
    {
        Log.Information("正在启动游戏。 {game}", descriptor.FilePath);

        var simulator = AppContainer
            .GetService<GamePadConfigProvider>()
            .GetSimulators()
            .FirstOrDefault(s => s.SimulatorType == descriptor.Simulator);

        if (simulator == null)
        {
            throw new InvalidOperationException("Cannot found simulator define.");
        }

        try
        {
            if (!loadLastSession)
            {
                DeleteStateCache(descriptor, simulator);
            }

            var gameParams = simulator.BuildParams(descriptor.FilePath, loadLastSession);
            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = simulator.FilePath,
                Arguments = gameParams,
                UseShellExecute = true, // Use shell execute to open the game
                CreateNoWindow = true, // Do not create a console window
            };

            // Start the game process
            var process = new System.Diagnostics.Process { StartInfo = startInfo };
            process.Start();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to start game: {ex.Message}");
            Log.Error(ex, "启动游戏失败. {game}", descriptor.FilePath);
        }
    }

    private void DeleteStateCache(GameDescriptor descriptor, GameSimulator simulator)
    {
        if (File.Exists(descriptor.StateCacheFilePath))
        {
            File.Delete(descriptor.StateCacheFilePath);
            Log.Information("删除游戏缓存。{file}", descriptor.StateCacheFilePath);
        }

        var cacheFile = Path.Combine(
            simulator.StateCacheFolder,
            Path.GetFileNameWithoutExtension(descriptor.FilePath) + ".rgd"
        );
        if (File.Exists(cacheFile))
        {
            File.Delete(cacheFile);
            Log.Information("删除游戏缓存。{file}", cacheFile);
        }
    }

    public void KillAllGame()
    {
        var simulators = AppContainer.GetService<GamePadConfigProvider>().GetSimulators();

        foreach (var simulator in simulators)
        {
            simulator.Exit();
        }
    }
}
