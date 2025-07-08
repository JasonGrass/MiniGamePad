using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GamePad.Business.Config;
using GamePad.Business.Game;
using Microsoft.Extensions.DependencyInjection;

namespace GamePad.Business;

public class BusinessStartup
{
    public static void Initialize(IServiceCollection services)
    {
        services.AddSingleton<GamePadConfigProvider>();
        services.AddSingleton<GameListProvider>();
        services.AddSingleton<GameRunner>();
    }
}
