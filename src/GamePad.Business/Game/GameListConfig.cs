using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GamePad.Business.Models;

namespace GamePad.Business.Game;

public class GameListConfig
{
    public List<GameDescriptor> Games { get; set; } = [];
}
