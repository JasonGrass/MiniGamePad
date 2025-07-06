using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GamePad.Foundation;

public class AppBasePath
{
    public static string GetAppDataFolder()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        // var folder = AppDomain.CurrentDomain.BaseDirectory;

        folder = Path.Combine(folder, "Jgrass", "GamePad");
        Directory.CreateDirectory(folder);

        return folder;
    }
}
