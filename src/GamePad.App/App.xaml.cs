using System.Windows;
using GamePad.Business;
using GamePad.Business.Config;
using GamePad.Business.Game;
using GamePad.Foundation;
using GamePad.Interactive.ViewModel;
using Serilog;

namespace GamePad.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        LogBuilder.Build();
        Log.Information("GamePad starting WPF {Runtime}", Environment.Version);
        DispatcherUnhandledException += (_, args) => Log.Fatal(args.Exception, "UI failure");
        var settings = new GamePadConfigProvider();
        settings.Load();
        var history = new GameHistory();
        var runner = new GameRunner(history, new MesenCapture());
        var model = new MainViewModel(new GameListProvider(settings, history), settings, history, runner);
        MainWindow = new MainWindow(model, settings, runner);
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
