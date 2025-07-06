using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GamePad.Business.Models;
using GamePad.Foundation;
using Serilog;
using Tomlet;

namespace GamePad.Business.Config;

public class GamePadConfigLoader
{
    public async Task<GamePadConfig> Load()
    {
        var file = GetConfigFile();
        var config = TomletMain.To<GamePadConfig>(await File.ReadAllTextAsync(file));

        Log.Information("[Config] loaded gamepad config");
        Log.Information(
            "[Config] games: {games}",
            string.Join(";", config.Games.Select(g => g.Name))
        );
        Log.Information(
            "[Config] simulators: {simulators}",
            string.Join(";", config.Simulators.Select(s => s.SimulatorName))
        );

        foreach (var simulator in config.Simulators)
        {
            Log.Information(
                "[Config] load simulator. {name} {path}",
                simulator.SimulatorName,
                simulator.FilePath
            );
        }

        return config;
    }

    private string GetConfigFile()
    {
        var folder = AppBasePath.GetAppDataFolder();

        var file = Path.Combine(folder, "gamepad.toml");

        if (!File.Exists(file))
        {
            BuildDemoConfig(file);
        }

        return file;
    }

    private void BuildDemoConfig(string file)
    {
        Log.Information("[Config] build demo config");

        string tomlString = TomletMain.TomlStringFrom(
            new GamePadConfig()
            {
                Games = new List<GameDescriptor>()
                {
                    new GameDescriptor()
                    {
                        Id = "demo",
                        Name = "Demo Game",
                        Description = "This is a demo game for testing purposes.",
                        MainImagePath = "path/to/demo.jpg(相对路径相对于FilePath)",
                        Labels = new List<string> { "Demo", "Test" },
                        FilePath = "path/to/demo.exe",
                    },
                },
                Simulators = new List<GameSimulator>()
                {
                    new GameSimulator()
                    {
                        SimulatorName = "demo-simulator",
                        FilePath = "path/to/simulator.exe",
                        SimulatorType = GameSimulatorType.None,
                    },
                },
            }
        );

        File.WriteAllText(file, tomlString);
    }

    private IList<GameDescriptor> GetTestGames()
    {
        var demoGames = new List<GameDescriptor>
        {
            new GameDescriptor
            {
                Id = "1",
                Name = "刺客信条：英灵殿",
                Description = "在维京时代探索开放世界的动作冒险游戏",
                MainImagePath = "path/to/assassinscreed.jpg",
                Labels = new List<string> { "动作", "冒险", "开放世界" },
                RecentlyPlayTime = DateTime.Now.AddDays(-1),
                FilePath = "path/to/assassinscreed.exe",
                Simulator = GameSimulatorType.Mesen,
            },
            new GameDescriptor
            {
                Id = "2",
                Name = "赛博朋克2077",
                Description = "未来主义的开放世界RPG游戏",
                MainImagePath = "path/to/cyberpunk.jpg",
                Labels = new List<string> { },
                RecentlyPlayTime = DateTime.Now.AddDays(-2),
                FilePath = "path/to/cyberpunk.exe",
            },
            new GameDescriptor
            {
                Id = "3",
                Name = "巫师3：狂猎",
                Description = "获奖无数的开放世界角色扮演游戏",
                MainImagePath = "path/to/witcher3.jpg",
                Labels = new List<string> { "角色扮演", "奇幻", "开放世界" },
                RecentlyPlayTime = DateTime.Now.AddDays(-5),
                FilePath = "path/to/witcher3.exe",
            },
            new GameDescriptor
            {
                Id = "4",
                Name = "文明VI",
                Description = "经典回合制策略游戏",
                MainImagePath = "path/to/civ6.jpg",
                Labels = new List<string> { "策略", "回合制", "历史" },
                RecentlyPlayTime = DateTime.Now.AddDays(-3),
                FilePath = "path/to/civ6.exe",
            },
            new GameDescriptor
            {
                Id = "5",
                Name = "极限竞速：地平线5",
                Description = "开放世界赛车游戏",
                MainImagePath = "path/to/forzahorizon5.jpg",
                Labels = new List<string> { "赛车", "开放世界", "体育" },
                RecentlyPlayTime = DateTime.Now.AddDays(-7),
                FilePath = "path/to/forzahorizon5.exe",
            },
            new GameDescriptor
            {
                Id = "6",
                Name = "艾尔登法环",
                Description = "由宫崎英高创作的开放世界动作RPG",
                MainImagePath = "path/to/eldenring.jpg",
                Labels = new List<string> { "动作", "角色扮演", "开放世界" },
                RecentlyPlayTime = DateTime.Now.AddHours(-12),
                FilePath = "path/to/eldenring.exe",
            },
            new GameDescriptor
            {
                Id = "7",
                Name = "星空",
                Description = "Bethesda的太空探索RPG游戏",
                MainImagePath = "path/to/starfield.jpg",
                Labels = new List<string> { "角色扮演", "科幻", "开放世界" },
                RecentlyPlayTime = DateTime.Now.AddDays(-4),
                FilePath = "path/to/starfield.exe",
            },
            new GameDescriptor
            {
                Id = "8",
                Name = "战神：诸神黄昏",
                Description = "奎托斯在北欧神话的冒险续集",
                MainImagePath = "path/to/godofwar.jpg",
                Labels = new List<string> { "动作", "冒险", "故事驱动" },
                RecentlyPlayTime = DateTime.Now.AddDays(-10),
                FilePath = "path/to/godofwar.exe",
            },
            new GameDescriptor
            {
                Id = "9",
                Name = "鬼泣5",
                Description = "卡普空的动作冒险游戏",
                MainImagePath = "path/to/devilmaycry5.jpg",
                Labels = new List<string> { "动作", "冒险", "战斗" },
                RecentlyPlayTime = DateTime.Now.AddDays(-15),
                FilePath = "path/to/devilmaycry5.exe",
            },
            new GameDescriptor
            {
                Id = "10",
                Name = "城市：天际线2",
                Description = "现代城市建设模拟游戏",
                MainImagePath = "path/to/citiesskylines2.jpg",
                Labels = new List<string> { "模拟", "建设", "管理" },
                RecentlyPlayTime = DateTime.Now.AddDays(-6),
                FilePath = "path/to/citiesskylines2.exe",
            },
            new GameDescriptor
            {
                Id = "11",
                Name = "死亡搁浅",
                Description = "小岛秀夫的后世界末日送货模拟",
                MainImagePath = "path/to/deathstranding.jpg",
                Labels = new List<string> { "冒险", "开放世界", "故事驱动" },
                RecentlyPlayTime = DateTime.Now.AddDays(-20),
                FilePath = "path/to/deathstranding.exe",
            },
            new GameDescriptor
            {
                Id = "12",
                Name = "怪物猎人：世界",
                Description = "狩猎巨大怪物的动作RPG",
                MainImagePath = "path/to/monsterhunterworld.jpg",
                Labels = new List<string> { "动作", "角色扮演", "多人" },
                RecentlyPlayTime = DateTime.Now.AddDays(-8),
                FilePath = "path/to/monsterhunterworld.exe",
            },
            new GameDescriptor
            {
                Id = "13",
                Name = "全面战争：战锤3",
                Description = "结合回合制战略与即时战术战斗",
                MainImagePath = "path/to/totalwarhammer3.jpg",
                Labels = new List<string> { "策略", "战术", "奇幻" },
                RecentlyPlayTime = DateTime.Now.AddDays(-9),
                FilePath = "path/to/totalwarhammer3.exe",
            },
            new GameDescriptor
            {
                Id = "14",
                Name = "荒野大镖客：救赎2",
                Description = "西部题材开放世界动作冒险游戏",
                MainImagePath = "path/to/rdr2.jpg",
                Labels = new List<string> { "动作", "冒险", "开放世界" },
                RecentlyPlayTime = DateTime.Now.AddDays(-12),
                FilePath = "path/to/rdr2.exe",
            },
            new GameDescriptor
            {
                Id = "15",
                Name = "最终幻想XIV",
                Description = "广受好评的MMORPG",
                MainImagePath = "path/to/ffxiv.jpg",
                Labels = new List<string> { "MMORPG", "角色扮演", "奇幻" },
                RecentlyPlayTime = DateTime.Now.AddHours(-5),
                FilePath = "path/to/ffxiv.exe",
            },
            new GameDescriptor
            {
                Id = "16",
                Name = "命运2",
                Description = "Bungie的在线多人第一人称射击游戏",
                MainImagePath = "path/to/destiny2.jpg",
                Labels = new List<string> { "射击", "多人", "科幻" },
                RecentlyPlayTime = DateTime.Now.AddDays(-14),
                FilePath = "path/to/destiny2.exe",
            },
            new GameDescriptor
            {
                Id = "17",
                Name = "死亡细胞",
                Description = "具有挑战性的2D肉鸽类游戏",
                MainImagePath = "path/to/deadcells.jpg",
                Labels = new List<string> { "肉鸽", "2D", "动作" },
                RecentlyPlayTime = DateTime.Now.AddDays(-11),
                FilePath = "path/to/deadcells.exe",
            },
            new GameDescriptor
            {
                Id = "18",
                Name = "哈迪斯",
                Description = "希腊神话主题的肉鸽类游戏",
                MainImagePath = "path/to/hades.jpg",
                Labels = new List<string> { "肉鸽", "动作", "独立" },
                RecentlyPlayTime = DateTime.Now.AddHours(-8),
                FilePath = "path/to/hades.exe",
            },
            new GameDescriptor
            {
                Id = "19",
                Name = "瘟疫传说：安魂曲",
                Description = "中世纪法国背景的动作冒险游戏",
                MainImagePath = "path/to/plaguetale.jpg",
                Labels = new List<string> { "冒险", "故事驱动", "历史" },
                RecentlyPlayTime = DateTime.Now.AddDays(-18),
                FilePath = "path/to/plaguetale.exe",
            },
            new GameDescriptor
            {
                Id = "20",
                Name = "星露谷物语",
                Description = "轻松的农场模拟游戏",
                MainImagePath = "path/to/stardewvalley.jpg",
                Labels = new List<string> { "模拟", "角色扮演", "独立" },
                RecentlyPlayTime = DateTime.Now.AddDays(-2),
                FilePath = "path/to/stardewvalley.exe",
            },
        };
        return demoGames;
    }
}
