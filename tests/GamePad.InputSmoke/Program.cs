using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using GamePad.Business;
using GamePad.Business.Config;
using GamePad.Business.Game;
using GamePad.Controller;
using GamePad.Interactive.ViewModel;
using GamePad.UI.View;

namespace GamePad.InputSmoke;

// Use a real WPF focus scope, but no XInput watcher, system shutdown handler or user data.
internal static class Program
{
    [STAThread]
    private static int Main()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.Source = new Uri("/GamePad.UI;component/Styles/Theme.xaml", UriKind.Relative);
        app.Startup += async (_, _) =>
        {
            try
            {
                await Verify(LibraryLayout.CoverGrid, 12);
                await Verify(LibraryLayout.LargePreview, 12);
                await Verify(LibraryLayout.CoverGrid, 0);
                app.Shutdown(0);
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                app.Shutdown(1);
            }
        };
        return app.Run();
    }

    private static async Task Verify(LibraryLayout layout, int count)
    {
        var root = Directory.CreateTempSubdirectory("gamepad-input-");
        var window = new Window { Title = "GamePad · 导航测试", Width = 1120, Height = 720 };
        try
        {
            for (int i = 0; i < count; i++)
                File.WriteAllText(Path.Combine(root.FullName, $"{i:D2}.nes"), i.ToString());
            var settings = new GamePadConfigProvider(root.FullName);
            settings.Current.Layout = layout;
            settings.Current.GameFolders.Add(root.FullName);
            var history = new GameHistory(root.FullName);
            var model = new MainViewModel(new GameListProvider(settings, history), settings,
                history, new GameRunner(history, new NoCapture()));
            var view = new MainView(model, settings);
            int shutdownRequests = 0;
            view.ShutdownRequested += (_, _) => shutdownRequests++;
            window.Content = view;
            window.Show();
            window.Activate();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            for (int i = 0; model.Busy && i < 100; i++) await Task.Delay(50);
            Check(window.IsActive && !model.Busy && model.Cards.Count == count, "Window or library not ready");

            var pad = new PadInput();
            async Task Press(ushort buttons)
            {
                view.OnPad(1, pad.Read(buttons, 0, 0, Environment.TickCount64));
                pad.Read(0, 0, 0, Environment.TickCount64);
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            }
            const ushort up = 1, down = 2, left = 4, right = 8, a = 0x1000, b = 0x2000, y = 0x8000;
            void Expect(string name) => Check(Keyboard.FocusedElement is Button button && button.Name == name,
                $"Expected focus on {name}, got {(Keyboard.FocusedElement as FrameworkElement)?.Name}");

            await Press(up);
            Expect("PowerButton");
            await Press(left);
            Check(Keyboard.FocusedElement is Button tool && tool.Name != "PowerButton", "Toolbar left");
            await Press(right);
            Expect("PowerButton");
            await Press(down);
            Check(view.IsKeyboardFocused, "Return to library");
            if (count > 0)
            {
                await Press(down);
                Check(model.Selected != model.Cards[0], "Move to lower row");
            }
            var selected = model.Selected;
            await Press(y);
            Expect("PowerButton");
            await Press(a);
            Expect("Primary");
            await Press(down);
            Expect("Secondary");
            await Press(a);
            Expect("CancelButton");
            await Press(b);
            Expect("PowerButton");
            Check(shutdownRequests == 0, "Cancel must not request shutdown");
            await Press(a);
            await Press(down);
            await Press(a);
            await Press(up);
            Expect("Primary");
            await Press(a);
            Check(shutdownRequests == 1, "Expected exactly one simulated shutdown request");
            await Press(b);
            Check(view.IsKeyboardFocused && model.Selected == selected, "Restore selection");
            await Press(y);
            await Press(a);
            await Press(a);
            Check(!window.IsVisible, "Exit must close the test window");
            Console.WriteLine($"PASS {layout}, {count} games");
        }
        finally
        {
            if (window.IsVisible) window.Close();
            root.Delete(true);
        }
    }

    private static void Check(bool success, string message)
    {
        if (!success) throw new InvalidOperationException(message);
    }

    private sealed class NoCapture : IGameCapture
    {
        public Task CaptureAsync(Process process, string destination, CancellationToken token) =>
            throw new InvalidOperationException("Unexpected game launch");
    }
}
