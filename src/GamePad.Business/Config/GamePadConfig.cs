using GamePad.Business.Models;

namespace GamePad.Business.Config;

public enum LibraryLayout { CoverGrid, LargePreview }

public class GamePadConfig
{
    public LibraryLayout Layout { get; set; } = LibraryLayout.CoverGrid;
    public IList<string> GameFolders { get; set; } = [];
    public IList<string> TopLevelOnly { get; set; } = [];
    public IList<GameSimulator> Simulators { get; set; } = [];

    public GameSimulator? Mesen() =>
        Simulators.FirstOrDefault(s => s.SimulatorType == GameSimulatorType.Mesen);

    public bool Recursive(string folder) =>
        !TopLevelOnly.Contains(folder, StringComparer.OrdinalIgnoreCase);
}
