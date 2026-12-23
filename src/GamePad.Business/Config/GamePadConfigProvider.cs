using GamePad.Foundation;
using Serilog;
using Tomlet;

namespace GamePad.Business.Config;

public sealed class GamePadConfigProvider
{
    public string DataDirectory { get; }
    public GamePadConfigLoader Loader { get; }

    public GamePadConfigProvider(string? dataDirectory = null)
    {
        DataDirectory = dataDirectory ?? AppBasePath.GetAppDataFolder();
        Loader = new(DataDirectory);
    }
    public GamePadConfig Current { get; private set; } = new();
    public string? Error { get; private set; }

    public void Load()
    {
        try { Current = Loader.Load(); }
        catch (Exception e)
        {
            Log.Error(e, "Failed to read gamepad.toml");
            Error = "配置读取失败，已停止写入。请修复 gamepad.toml 后重启。" + e.Message;
        }
    }

    public GamePadConfig Edit() =>
        TomletMain.To<GamePadConfig>(TomletMain.TomlStringFrom(Current));

    public void Save(GamePadConfig draft)
    {
        if (Error != null) throw new InvalidOperationException(Error);
        Loader.Save(draft);
        Current = draft;
    }
}
