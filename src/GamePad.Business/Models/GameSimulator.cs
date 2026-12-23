namespace GamePad.Business.Models;

public class GameSimulator
{
    public string SimulatorName { get; set; } = "";
    public GameSimulatorType SimulatorType { get; set; }
    public string FilePath { get; set; } = "";
    public string StateCacheFolder { get; set; } = "";
    public bool Fullscreen { get; set; } = true;
    public bool EnableAudio { get; set; } = true;
    public bool AlwaysOnTop { get; set; } = true;
    public string AspectRatio { get; set; } = "Auto";
    public string ExtraArguments { get; set; } = "";
}

public enum GameSimulatorType { None, Mesen }
