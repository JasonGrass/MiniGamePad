using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

namespace GamePad.Foundation;

public static class AppContainer
{
    private static IServiceProvider? _serviceProvider;

    public static IServiceProvider ServiceProvider =>
        _serviceProvider
        ?? throw new InvalidOperationException("ServiceProvider is not initialized.");

    public static T GetService<T>()
        where T : class
    {
        if (ServiceProvider == null)
        {
            throw new InvalidOperationException("ServiceProvider is not initialized.");
        }
        return ServiceProvider.GetService<T>()
            ?? throw new InvalidOperationException(
                $"Service of type {typeof(T)} is not registered."
            );
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void SetServiceProvider(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }
}
