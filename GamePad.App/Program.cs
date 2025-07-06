using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GamePad.Foundation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace GamePad.App;

internal static class Program
{
    /*
     * [GitHub - abdes/winui-override-main: A WinUI 3 visual studio solution for an application that uses a custom `Main` entry point instead of the default XAML entry point.]
     * (https://github.com/abdes/winui-override-main )
     *
     * [How to create a single-instanced WinUI app with C# - Windows apps | Microsoft Learn]
     * (https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/applifecycle/applifecycle-single-instance )
     *
     * [c# - Why doesn't the .NET Generic Host stop when used with WinUI3? - Stack Overflow]
     * (https://stackoverflow.com/questions/67825363/why-doesnt-the-net-generic-host-stop-when-used-with-winui3#comment119885554_67825363 )
     */

    [STAThread]
    static void Main(string[] args)
    {
        LogBuilder.Build();

        Log.Information("========App Start========");

        var host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddHostedService<WinUiHostedService<App>>();
                Startup.Initialize(services);
            })
            .Build();

        AppContainer.SetServiceProvider(host.Services);

        host.Run();
    }
}
