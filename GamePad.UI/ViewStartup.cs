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
    internal static IMessageBoxHelper? MessageBoxHelper { private get; set; }

    public static void Initialize(IServiceCollection services)
    {
        services.AddSingleton<IDispatcherHelper, DispatcherHelper>();
        services.AddSingleton<IMessageBoxHelper>(_ =>
        {
            if (MessageBoxHelper == null)
            {
                throw new InvalidOperationException("MessageBoxHelper not init");
            }

            return MessageBoxHelper;
        });
    }
}
