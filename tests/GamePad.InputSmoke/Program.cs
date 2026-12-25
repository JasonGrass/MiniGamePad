using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using GamePad.Business;
using GamePad.Business.Config;
using GamePad.Business.Game;
using GamePad.Business.Models;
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
            settings.Current.Simulators.Add(new GameSimulator
            {
                SimulatorType = GameSimulatorType.Mesen,
                StateCacheFolder = root.FullName
            });
            var history = new GameHistory(root.FullName);
            var model = new MainViewModel(new GameListProvider(settings, history), settings,
                history, new TestRunner(history));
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
            await Press(0x4000);
            Check(model.Selected?.IsFavorite != true, "X on toolbar must not favorite a game");
            await Press(left);
            Check(Keyboard.FocusedElement is Button tool && tool.Name != "PowerButton", "Toolbar left");
            await Press(right);
            Expect("PowerButton");
            await Press(down);
            Check(view.IsKeyboardFocused, "Return to library");
            if (count > 0)
            {
                await VerifyFavorites(view, model, Press);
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

    private static IEnumerable<Button> Buttons(DependencyObject element)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
        {
            var child = VisualTreeHelper.GetChild(element, i);
            if (child is Button button) yield return button;
            else foreach (var nested in Buttons(child)) yield return nested;
        }
    }

    private static async Task VerifyFavorites(MainView view, MainViewModel model, Func<ushort, Task> press)
    {
        var original = model.Cards.ToArray();
        await press(8);
        await press(0x4000);
        Check(original[1].IsFavorite && model.Selected == original[1], "X must favorite the selected game");
        var tile = Buttons(view).Single(button => button.DataContext == original[2]);
        var badge = (Border)tile.Template.FindName("FavoriteBadge", tile);
        var menu = tile.ContextMenu!;
        menu.PlacementTarget = tile;
        foreach (var label in new[] { "收藏", "取消收藏", "收藏" })
        {
            menu.IsOpen = true;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var item = (MenuItem)menu.Items[0];
            Check(Equals(item.Header, label), "Wrong favorite action");
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            menu.IsOpen = false;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Check(badge.IsVisible == (label == "收藏") && original[1].IsFavorite, "Wrong card badge");
            Check(model.Cards.SequenceEqual(original) && model.Selected == original[1], "Menu moved selection");
        }
        model.Filter("02");
        model.Filter("");
        Check(model.Cards.SequenceEqual(original), "Search reordered games");
        await model.RefreshAsync(force: true);
        Check(model.Cards.Select(c => c.Id).SequenceEqual(original.Select(c => c.Id)), "Rescan reordered games");
        Check(model.Cards[1].IsFavorite && model.Cards[2].IsFavorite, "Rescan lost stars");
        await model.StartAsync(model.Cards[5], false);
        Check(model.Cards.Take(4).Select(c => c.Name).SequenceEqual(["02", "01", "05", "00"])
            && model.Selected == model.Cards[2], "Wrong order or selection after playing");
        await model.StartAsync(model.Cards[1], false);
        Check(model.Cards[0].Name == "02", "Playing a favorite changed favorite order");
        await press(4);
        await press(0x4000);
        Check(!model.Cards[0].IsFavorite && model.Cards[0].Name == "02", "X did not remove star in place");
        await model.RefreshAsync(first: true);
        Check(model.Cards.Take(4).Select(c => c.Name).SequenceEqual(["01", "05", "00", "02"])
            && !model.Cards[3].IsFavorite, "Wrong order after reopening");
        await model.StartAsync(model.Cards.Single(c => c.Name == "09"), false);
        Check(model.Cards.Take(4).Select(c => c.Name).SequenceEqual(["01", "09", "05", "00"]),
            "Unfavorited games must be sorted by most recent play");
    }

    private static void Check(bool success, string message)
    {
        if (!success) throw new InvalidOperationException(message);
    }

    private sealed class TestRunner(GameHistory history) : IGameRunner
    {
        public Task RunAsync(LibraryGame item, GameSimulator simulator, bool resume)
        {
            history.Played(item.Game.Id);
            return Task.CompletedTask;
        }
    }
}
