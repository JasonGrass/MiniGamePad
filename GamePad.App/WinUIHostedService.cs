using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GamePad.Business.Config;
using GamePad.Business.Game;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace GamePad.App;

public class WinUiHostedService<TApplication> : IHostedService, IDisposable
    where TApplication : Application, new()
{
    private readonly IHostApplicationLifetime _hostApplicationLifetime;
    private readonly IServiceProvider _serviceProvider;

    public WinUiHostedService(
        IHostApplicationLifetime hostApplicationLifetime,
        IServiceProvider serviceProvider
    )
    {
        _hostApplicationLifetime = hostApplicationLifetime;
        _serviceProvider = serviceProvider;
    }

    public void Dispose() { }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var configProvider = _serviceProvider.GetService<GamePadConfigProvider>();
        var gameProvider = _serviceProvider.GetService<GameListProvider>();
        if (configProvider == null)
        {
            throw new InvalidOperationException("No GamePadConfigProvider");
        }

        if (gameProvider == null)
        {
            throw new InvalidOperationException("No GameListProvider");
        }

        await configProvider.Load();
        await gameProvider.Load();

        var thread = new Thread(Main) { Name = "UI" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    private void Main()
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(
            (p) =>
            {
                var dispatcherQueue = DispatcherQueue.GetForCurrentThread();
                Startup.DispatcherQueue = dispatcherQueue;
                var context = new DispatcherQueueSynchronizationContext(dispatcherQueue);
                SynchronizationContext.SetSynchronizationContext(context);
                var application = new TApplication();
            }
        );
        _hostApplicationLifetime.StopApplication();
    }
}
