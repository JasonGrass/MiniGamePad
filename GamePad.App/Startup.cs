using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GamePad.Business;
using GamePad.Controller;
using GamePad.UI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;

namespace GamePad.App;

internal class Startup
{
    internal static DispatcherQueue? DispatcherQueue;

    public static void Initialize(IServiceCollection services)
    {
        services.AddSingleton<DispatcherQueue>(_ =>
        {
            if (DispatcherQueue == null)
            {
                throw new InvalidOperationException("Dispatcher queue not init");
            }
            return DispatcherQueue;
        });
        ViewStartup.Initialize(services);
        BusinessStartup.Initialize(services);

        services.AddSingleton<XPadKeyboardListener>();
    }
}
