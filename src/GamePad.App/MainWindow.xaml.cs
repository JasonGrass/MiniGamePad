using System.Diagnostics;
using System.IO;
using System.Windows;
using GamePad.Business;
using GamePad.Business.Config;
using GamePad.Controller;
using GamePad.Controller.Watcher;
using GamePad.Interactive.ViewModel;
using GamePad.UI.View;
using Serilog;

namespace GamePad.App;

public partial class MainWindow : Window
{
    private readonly XPadWatcher _pad = new();
    private readonly long[] _lastHome = new long[4];

    public MainWindow(MainViewModel model, GamePadConfigProvider settings, GameRunner runner)
    {
        InitializeComponent();
        var view = new MainView(model, settings);
        view.ShutdownRequested += (_, _) =>
        {
            try { Process.Start(Path.Combine(Environment.SystemDirectory, "shutdown.exe"), "/s /t 0"); }
            catch (Exception ex) { model.Error = ex.Message; }
        };
        Content = view;
        SizeChanged += (_, _) =>
        {
            double scale = Math.Clamp(Math.Min(ActualWidth / 1536, ActualHeight / 864), .85, 2);
            view.LayoutTransform = new System.Windows.Media.ScaleTransform(scale, scale);
        };
        PreviewKeyDown += (_, e) => view.OnKeyboard(e);
        Activated += (_, _) => Log.Information("Library window active");
        Deactivated += (_, _) => Log.Information("Library window inactive");
        _pad.StatusChanged += status => Dispatcher.InvokeAsync(() => view.SetPadStatus(status));
        _pad.Pressed += (slot, key) => Dispatcher.InvokeAsync(() =>
        {
            if (key == SimplePadButtonType.Home && model.Running)
            {
                var now = Environment.TickCount64;
                ref long last = ref _lastHome[slot - 1];
                if (last != 0 && now - last < 3000)
                {
                    last = 0;
                    Log.Information("XInput slot {Slot} double Guide, requesting Mesen close", slot);
                    if (runner.CloseCurrent()) view.TryActivateOnCurrentDesktop();
                }
                else last = now;
                return;
            }
            if (model.Running) return;
            view.OnPad(slot, key);
        });
        Loaded += (_, _) => _pad.Start();
        Closed += (_, _) => _pad.Dispose();
    }
}
