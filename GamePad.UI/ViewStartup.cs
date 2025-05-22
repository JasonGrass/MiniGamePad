using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GamePad.Interactive.Utils;
using GamePad.UI.Utils;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;

namespace GamePad.UI;

public class ViewStartup
{
    public static void Initialize(IServiceCollection services)
    {
        services.AddSingleton<IDispatcherHelper, DispatcherHelper>();
    }
}
