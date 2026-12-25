using System.IO;
using Microsoft.Win32;

namespace GamePad.UI.Utils;

internal static class WindowsStartup
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "GamePad.App";

    public static string? Read()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(ValueName) as string;
    }

    public static string Command()
    {
        var path = Environment.ProcessPath;
        if (path == null || Path.GetFileName(path).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase))
            path = Path.Combine(AppContext.BaseDirectory, "GamePad.App.exe");
        if (!File.Exists(path))
            throw new FileNotFoundException("未找到 GamePad 可执行文件。");
        return $"\"{path}\"";
    }

    public static void Write(string? command)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (command == null) key.DeleteValue(ValueName, throwOnMissingValue: false);
        else key.SetValue(ValueName, command);
    }
}
