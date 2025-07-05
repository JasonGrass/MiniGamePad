using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GamePad.Business.Models;

namespace GamePad.Business.Config;

public class GamePadConfig
{
    public IList<GameSimulator> Simulators { get; set; } = new List<GameSimulator>(0);

    public IList<GameDescriptor> Games { get; set; } = new List<GameDescriptor>(0);
}
