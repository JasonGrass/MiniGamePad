namespace GamePad.Business.Models;

public class GameSimulator
{
    public string SimulatorName { get; set; } = "";

    public GameSimulatorType SimulatorType { get; set; }

    public string FilePath { get; set; } = "";
}

public enum GameSimulatorType
{
    None,
    Mesen,
}

public static class GameSimulatorExtensions
{
    public static string BuildParams(this GameSimulator simulator, string filePath)
    {
        if (simulator.SimulatorType == GameSimulatorType.Mesen)
        {
            return BuildMesenParams(filePath);
        }

        return "";
    }

    private static string BuildMesenParams(string gameFile)
    {
        return $"{gameFile} /DoNotSaveSettings /LoadLastSession /fullscreen /Region = Auto /VideoFilter = NTSC ";
    }
}
