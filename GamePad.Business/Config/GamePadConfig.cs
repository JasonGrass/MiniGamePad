using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GamePad.Business.Models;
using Tomlet.Attributes;

namespace GamePad.Business.Config;

public class GamePadConfig
{
    public IList<GameSimulator> Simulators { get; set; } = new List<GameSimulator>(0);

    /// <summary>
    /// 游戏缓存目录
    /// </summary>
    [TomlProperty("GameFolders")]
    public IList<string> GameFolders { get; set; } = new List<string>(0);
}
