namespace GamePad.Foundation;

public static class AppBasePath
{
    public static string GetAppDataFolder()
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Directory.CreateDirectory(Path.Combine(root, "Jgrass", "GamePad")).FullName;
    }
}
