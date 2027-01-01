using GamePad.Business.Models;

namespace GamePad.Business.Config;

public enum LibraryLayout { CoverGrid, LargePreview }

public class GamePadConfig
{
    public LibraryLayout Layout { get; set; } = LibraryLayout.CoverGrid;
    public bool AutoRestoreFocus { get; set; } = true;
    public bool LibraryLocked { get; set; }
    public List<string> GameFolders { get; set; } = [];
    public List<string> TopLevelOnly { get; set; } = [];
    public List<GameSimulator> Simulators { get; set; } = [];

    public GameSimulator? Mesen() =>
        Simulators.FirstOrDefault(s => s.SimulatorType == GameSimulatorType.Mesen);

    public bool Recursive(string folder) =>
        !TopLevelOnly.Contains(folder, StringComparer.OrdinalIgnoreCase);
}
