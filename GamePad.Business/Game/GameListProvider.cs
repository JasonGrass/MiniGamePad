using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GamePad.Business.Config;
using GamePad.Business.Models;

namespace GamePad.Business.Game;

public class GameListProvider
{
    private GameListConfig? _config;

    public async Task Load()
    {
        var config = await new GameListLoader().Load();
        _config = config;
    }

    public IList<GameDescriptor> GetGames()
    {
        if (_config == null)
        {
            throw new InvalidOperationException("Configuration has not been loaded.");
        }

        return _config.Games.Where(g => File.Exists(g.FilePath)).ToList();
    }
}
