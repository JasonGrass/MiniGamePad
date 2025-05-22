using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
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

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var thread = new Thread(Main) { Name = "UI" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return Task.CompletedTask;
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
