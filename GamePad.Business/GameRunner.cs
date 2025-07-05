using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GamePad.Business.Config;
using GamePad.Business.Models;
using GamePad.Foundation;

namespace GamePad.Business;

public class GameRunner
{
    public void StartGame(GameDescriptor descriptor)
    {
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
            var gameParams = simulator.BuildParams(descriptor.FilePath);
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
            // Handle exceptions such as file not found, access denied, etc.
        }
    }

    public void KillAllGame()
    {
        var simulators = AppContainer.GetService<GamePadConfigProvider>().GetSimulators();

        foreach (var simulator in simulators)
        {
            var fileInfo = new FileInfo(simulator.FilePath);

            if (!fileInfo.Exists)
            {
                continue;
            }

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
    }
}
