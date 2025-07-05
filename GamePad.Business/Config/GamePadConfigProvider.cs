using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GamePad.Business.Models;

namespace GamePad.Business.Config;

public class GamePadConfigProvider
{
    private GamePadConfig? _config;

    public async Task Load()
    {
        var config = await new GamePadConfigLoader().Load();
        _config = config;
    }

    public IList<GameDescriptor> GetGames()
    {
        if (_config == null)
        {
            throw new InvalidOperationException("Configuration has not been loaded.");
        }
        return _config.Games;
    }

    public IList<GameSimulator> GetSimulators()
    {
        if (_config == null)
        {
            throw new InvalidOperationException("Configuration has not been loaded.");
        }
        return _config.Simulators;
    }
}
