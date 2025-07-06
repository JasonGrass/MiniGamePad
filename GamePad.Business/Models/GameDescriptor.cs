using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GamePad.Business.Models;

public class GameDescriptor
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public string Description { get; set; } = "";

    public string MainImagePath { get; set; } = "";

    public IList<string> Labels { get; set; } = [];

    public DateTime? RecentlyPlayTime { get; set; }

    /// <summary>
    /// 游戏文件路径
    /// </summary>
    public string FilePath { get; set; } = "";

    public GameSimulatorType Simulator { get; set; }

    /// <summary>
    /// 游戏进度环境文件
    /// </summary>
    public string StateCacheFilePath { get; set; } = "";
}
