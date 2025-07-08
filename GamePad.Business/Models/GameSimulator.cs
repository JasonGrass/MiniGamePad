using System.Diagnostics;
using GamePad.Business.Config;
using GamePad.Business.Game;
using GamePad.Foundation;
using Serilog;

namespace GamePad.Business.Models;

public class GameSimulator
{
    public string SimulatorName { get; set; } = "";

    public GameSimulatorType SimulatorType { get; set; }

    public string FilePath { get; set; } = "";

    /// <summary>
    /// 游戏状态缓存文件夹路径
    /// </summary>
    public string StateCacheFolder { get; set; } = "";
}

public enum GameSimulatorType
{
    None,
    Mesen,
}

public static class GameSimulatorExtensions
{
    public static string BuildParams(
        this GameSimulator simulator,
        string filePath,
        bool loadLastSession
    )
    {
        if (simulator.SimulatorType == GameSimulatorType.Mesen)
        {
            return BuildMesenParams(filePath, loadLastSession);
        }

        return "";
    }

    public static void Exit(this GameSimulator simulator)
    {
        if (simulator.SimulatorType == GameSimulatorType.Mesen)
        {
            ExitMesen(simulator);
        }
    }

    private static string BuildMesenParams(string gameFile, bool loadLastSession)
    {
        var command =
            $"\"{gameFile}\" --fullscreen --audio.enableAudio=true --video.aspectRatio=Auto --preferences.alwaysOnTop=true";

        if (loadLastSession)
        {
            command = $"{command} --loadLastSession";
        }

        return command;
    }

    private static void ExitMesen(GameSimulator simulator)
    {
        var fileInfo = new FileInfo(simulator.FilePath);

        if (!fileInfo.Exists)
        {
            return;
        }

        var processes = GetProcesses(simulator);
        if (!processes.Any())
        {
            return;
        }

        var game = AppContainer
            .GetService<GameListProvider>()
            .GetGames()
            .FirstOrDefault(g => g.Name == "mesen_exit");

        if (game == null)
        {
            Log.Warning("没有找到 mesen_exit 游戏，直接关闭 mesen 进程");
            KillProcess(simulator);
            return;
        }

        AppContainer.GetService<GameRunner>().StartGame(game, false);
        Task.Delay(1000)
            .ContinueWith(_ =>
            {
                KillProcess(simulator);
            });

        Log.Information("退出 mesen");
    }

    private static void KillProcess(GameSimulator simulator)
    {
        var name = Path.GetFileNameWithoutExtension(simulator.FilePath);

        try
        {
            var processes = System.Diagnostics.Process.GetProcessesByName(name);
            foreach (var process in processes)
            {
                process.Kill();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to kill game process: {ex.Message}");
            // Handle exceptions such as access denied, process not found, etc.
        }
    }

    private static Process[] GetProcesses(GameSimulator simulator)
    {
        var name = Path.GetFileNameWithoutExtension(simulator.FilePath);
        var processes = System.Diagnostics.Process.GetProcessesByName(name);

        return processes;
    }
}
