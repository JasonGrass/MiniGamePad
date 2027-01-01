using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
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
                await VerifyOtherDesktop();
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
            var covers = new Queue<string?>();
            var view = new MainView(model, settings, () => covers.Dequeue());
            int shutdownRequests = 0;
            view.ShutdownRequested += (_, _) => shutdownRequests++;
            window.Content = view;
            window.Show();
            window.Activate();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            for (int i = 0; model.Busy && i < 100; i++) await Task.Delay(50);
            Check(window.IsActive && !model.Busy && model.Cards.Count == count, "Window or library not ready");
            if (count == 0) await VerifyFocusRecovery(window, view, model);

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
            await Press(0x200);
            Expect("PowerButton");
            await Press(0x4000);
            Check(model.Selected?.IsFavorite != true, "X on toolbar must not favorite a game");
            await Press(left);
            Check(Keyboard.FocusedElement is Button tool && tool.Name != "PowerButton", "Toolbar left");
            await Press(right);
            Expect("PowerButton");
            await Press(down);
            Check(view.IsKeyboardFocused, "Return to library");
            await Press(0x200);
            if (count > 0)
            {
                var card = model.Selected!;
                var tile = Buttons(view).Single(button => button.DataContext == card);
                var menu = tile.ContextMenu!;
                Check(menu.IsOpen && menu.DataContext == card, "RB must open the selected game menu");
                Check(!menu.Items.OfType<MenuItem>().Any(i => i.IsHighlighted), "Menu opened with an action selected");
                await Press(a);
                Check(menu.IsOpen && !card.IsFavorite, "A on the guide performed an action");
                var actions = menu.Items.OfType<MenuItem>().Where(i => i.IsEnabled).ToArray();
                Check(actions.Select(i => i.Header).SequenceEqual(["收藏", "更换封面"]), "Wrong enabled menu actions");
                var favorite = actions[0];
                await Press(down);
                Check(favorite.IsKeyboardFocused && favorite.ActualHeight >= 46 && favorite.FontSize >= 16,
                    "Expected large, focused menu item");
                await Press(down);
                Check(actions[1].IsKeyboardFocused, "Change cover not reachable");
                await Press(down);
                Check(favorite.IsKeyboardFocused && model.Selected == card, "Disabled action or library received focus");
                await Press(b);
                Check(!menu.IsOpen && view.IsKeyboardFocused && model.Selected == card, "B did not return to game");
                view.OnPad(1, pad.Read(0, 0, 0, Environment.TickCount64, 255));
                pad.Read(0, 0, 0, Environment.TickCount64);
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Check(menu.IsOpen && !favorite.IsHighlighted, "RT should reopen on the guide");
                await Press(down);
                await Press(a);
                Check(!menu.IsOpen && card.IsFavorite && model.Selected == card, "A did not activate favorite");
                await Press(0x4000);
                await VerifyFavorites(view, model, Press);
                await VerifyCoverRefresh(view, model, history);
                await VerifyCoverMenu(view, model, root.FullName, covers, Press);
                await VerifyBackupAndLock(view, model, settings, Press);
                await Press(down);
                Check(model.Selected != model.Cards[0], "Move to lower row");
            }
            else Check(view.IsKeyboardFocused, "Empty library opened menu");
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

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    private static async Task VerifyOtherDesktop()
    {
        var root = Directory.CreateTempSubdirectory("gamepad-desktop-");
        var window = new Window { WindowStyle = WindowStyle.None, WindowState = WindowState.Maximized };
        var peer = new Window { Title = "GamePad · 虚拟桌面测试", Width = 300, Height = 120 };
        try
        {
            var settings = new GamePadConfigProvider(root.FullName);
            var history = new GameHistory(root.FullName);
            var model = new MainViewModel(new GameListProvider(settings, history), settings, history, new TestRunner(history));
            bool current = false;
            var view = new MainView(model, settings, onCurrentDesktop: _ => current);
            window.Content = view;
            window.Show();
            peer.Show();
            peer.Activate();
            await Task.Delay(2300);
            Check(!view.TryActivateOnCurrentDesktop() && peer.IsActive, "Took focus from another desktop");
            current = true;
            await Task.Delay(2300);
            Check(window.IsActive, "Automatic recovery did not resume on return");
            Console.WriteLine("PASS simulated desktop switch");
        }
        finally
        {
            peer.Close();
            window.Close();
            root.Delete(true);
        }
    }

    private static async Task VerifyBackupAndLock(MainView view, MainViewModel model,
        GamePadConfigProvider settings, Func<ushort, Task> press)
    {
        const ushort start = 0x10, a = 0x1000, b = 0x2000, up = 1, x = 0x4000;
        SettingsDialog Dialog() => (SettingsDialog)((Border)view.FindName("Shade")).Child;
        Button ActionButton(string label) => Buttons(Dialog()).Single(btn => Equals(btn.Content, label));
        async Task OpenTab(int index)
        {
            await press(start);
            ((ListBox)Dialog().FindName("Navigation")).SelectedIndex = index;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        }
        async Task SetLock(bool locked)
        {
            await OpenTab(0);
            ((CheckBox)Dialog().FindName("LibraryLocked")).Focus();
            await press(a);
            await press(start);
            for (int i = 0; model.Busy && i < 100; i++) await Task.Delay(50);
            Check(settings.Current.LibraryLocked == locked && !model.Busy, "Failed to save lock state");
        }

        await OpenTab(5);
        Check(((TextBlock)Dialog().FindName("AppVersion")).Text.Length > 3 &&
            ActionButton("在 GitHub 上查看 MiniGamePad ↗").IsVisible, "Missing About content");
        await press(b);
        await SetLock(true);
        var card = model.Selected!;
        var favorite = card.IsFavorite;
        var cover = card.CoverPath;
        await press(x);
        await press(0x200);
        Check(view.IsKeyboardFocused && !((Button)view.FindName("ChangeCoverButton")).IsEnabled,
            "Locked library allowed the edit menu or cover button");
        model.SetCover(card, "changed");
        model.ClearCover(card);
        Check(card.IsFavorite == favorite && cover != null && card.CoverPath == cover, "Locked library changed");

        await OpenTab(4);
        ((TextBox)Dialog().FindName("BackupName")).Text = "节前";
        ActionButton("新建备份").Focus();
        await press(a);
        var backup = model.Backups.List().Single();
        var labels = Descendants<TextBlock>((ItemsControl)Dialog().FindName("BackupList")).Select(block => block.Text).ToList();
        Check(labels.Contains("节前") && labels.Contains(backup.CreatedLocal.ToString("yyyy-MM-dd HH:mm:ss"))
            && labels.Contains($"{backup.Count} 个收藏"), "Wrong backup details: " + string.Join(" | ", labels));
        Check(!ActionButton("合并恢复").IsEnabled
            && !ActionButton("完整还原").IsEnabled && !ActionButton("删除").IsEnabled, "Wrong locked backup actions");
        await press(b);
        await SetLock(false);
        await press(x);
        Check(model.Selected!.IsFavorite != favorite, "Unlock failed");
        await OpenTab(4);
        ActionButton("完整还原").Focus();
        await press(a);
        Check(Keyboard.FocusedElement is Button { Name: "CancelButton" }, "Restore should default to cancel");
        await press(b);
        Check(model.Selected.IsFavorite != favorite && Dialog().IsVisible, "Cancel restored or closed settings");
        await press(a);
        await press(up);
        await press(a);
        Check(model.Selected.IsFavorite == favorite, "Restore did not refresh star");
        ActionButton("删除").Focus();
        await press(a);
        await press(up);
        await press(a);
        await press(b);
        Check(model.Backups.List().Count == 0 && model.Selected.IsFavorite == favorite,
            "Leaving settings reverted a confirmed action");
    }

    private static async Task VerifyFocusRecovery(Window window, MainView view, MainViewModel model)
    {
        var peer = new Window { Title = "GamePad · 焦点测试", Width = 300, Height = 120 };
        try
        {
            window.WindowStyle = WindowStyle.None;
            window.WindowState = WindowState.Maximized;
            var handle = new WindowInteropHelper(window).Handle;
            peer.Show();
            peer.Activate();
            Check(peer.IsActive && !window.IsActive, "Test window must take focus");
            for (int i = 0; GetForegroundWindow() != handle && i < 30; i++) await Task.Delay(100);
            Check(window.IsActive && GetForegroundWindow() == handle, "Full-screen library did not regain focus");

            async Task ExpectNoRecovery(string reason)
            {
                peer.Activate();
                Check(peer.IsActive, "Test window must take focus");
                await Task.Delay(2300);
                Check(peer.IsActive, $"Library took focus during {reason}");
            }

            model.Running = true;
            await ExpectNoRecovery("emulation");
            model.Running = false;
            ComponentDispatcher.PushModal();
            try { await ExpectNoRecovery("a modal picker"); }
            finally { ComponentDispatcher.PopModal(); }

            window.Activate();
            async Task ToggleSetting(bool expected)
            {
                view.OnPad(1, SimplePadButtonType.Start);
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                var dialog = (SettingsDialog)((Border)view.FindName("Shade")).Child;
                var option = (CheckBox)dialog.FindName("AutoRestoreFocus");
                Check(option.IsChecked == expected, "Wrong focus recovery setting");
                option.Focus();
                view.OnPad(1, SimplePadButtonType.A);
                view.OnPad(1, SimplePadButtonType.Start);
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Check(!dialog.IsVisible, "Saving settings failed");
            }

            await ToggleSetting(true);
            await ExpectNoRecovery("opt-out");
            window.Activate();
            await ToggleSetting(false);
            peer.Activate();
            await Task.Delay(2300);
            Check(window.IsActive && GetForegroundWindow() == handle, "Re-enabling focus recovery required a restart");
            window.WindowState = WindowState.Normal;
            await ExpectNoRecovery("windowed mode");
        }
        finally
        {
            peer.Close();
            window.WindowStyle = WindowStyle.SingleBorderWindow;
            window.Activate();
            view.Focus();
        }
    }

    private static IEnumerable<Button> Buttons(DependencyObject element) => Descendants<Button>(element);

    private static IEnumerable<T> Descendants<T>(DependencyObject element) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
        {
            var child = VisualTreeHelper.GetChild(element, i);
            if (child is T match) yield return match;
            else foreach (var nested in Descendants<T>(child)) yield return nested;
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
            var item = menu.Items.OfType<MenuItem>().First(i => i.IsEnabled);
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

    private static async Task VerifyCoverRefresh(MainView view, MainViewModel model, GameHistory history)
    {
        var card = model.Selected!;
        history.SaveCapturedCover(card.Entry.Game, new(CoverQuality.Temporary, WidePng(Colors.Red)), 1);
        card.CoverPath = history.Cover(card.Entry.Game);
        await model.UpdatePreviewAsync();
        var preview = (Image)view.FindName("Preview");
        Check(CenterPixel(preview) == Colors.Red, "Temporary cover not shown");
        await model.StartAsync(card, false);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var tile = Buttons(view).Single(button => button.DataContext == card);
        var cover = (Image)tile.Template.FindName("Cover", tile);
        Check(CenterPixel(preview) == Colors.Blue, "Preview stale or off-center");
        Check(CenterPixel(cover) == Colors.Blue, "Cover stale or off-center");

        static Color CenterPixel(Image image)
        {
            var container = (FrameworkElement)VisualTreeHelper.GetParent(image);
            var bitmap = new RenderTargetBitmap((int)container.ActualWidth, (int)container.ActualHeight,
                96, 96, PixelFormats.Pbgra32);
            bitmap.Render(container);
            var pixel = new byte[4];
            bitmap.CopyPixels(new Int32Rect(bitmap.PixelWidth / 2, bitmap.PixelHeight / 2, 1, 1), pixel, 4, 0);
            return Color.FromRgb(pixel[2], pixel[1], pixel[0]);
        }
    }

    private static async Task VerifyCoverMenu(MainView view, MainViewModel model, string root,
        Queue<string?> covers, Func<ushort, Task> press)
    {
        var card = model.Selected!;
        var tile = Buttons(view).Single(button => button.DataContext == card);
        var menu = tile.ContextMenu!;
        menu.PlacementTarget = tile;
        async Task Clear(bool enabled = true)
        {
            menu.PlacementTarget = tile;
            menu.IsOpen = true;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var item = menu.Items.OfType<MenuItem>().SingleOrDefault(i => Equals(i.Header, "清除封面"));
            Check(item != null && item.IsEnabled == enabled, "Missing or incorrectly enabled clear cover action");
            if (enabled) item!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            menu.IsOpen = false;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        }

        await press(0x200);
        await press(1);
        Check(menu.IsOpen && Keyboard.FocusedElement is MenuItem { Header: "清除封面" },
            "Up from the guide did not focus the last available action");
        await press(0x1000);
        Check(card.CoverPath == null && model.Preview == null, "Automatic cover was not cleared immediately");
        await Clear(false);
        var manual = Path.Combine(root, "manual.png");
        File.WriteAllBytes(manual, WidePng(Colors.Green));
        covers.Enqueue(manual);
        await press(0x200);
        await press(2);
        await press(2);
        Check(Keyboard.FocusedElement is MenuItem { Header: "更换封面" }, "Change action is out of order");
        await press(0x1000);
        Check(!menu.IsOpen && view.IsKeyboardFocused && model.Selected == card && covers.Count == 1
            && card.CoverPath == null && model.Preview == null, "Controller opened the picker or changed the cover");
        var tip = (FrameworkElement)view.FindName("CoverTip");
        await Task.Delay(250);
        Check(tip.IsVisible && tip.Opacity > .9 && !tip.IsHitTestVisible, "Expected a non-blocking cover tip");
        await press(0x200);
        Check(menu.IsOpen, "Tip blocked controller input");
        await press(0x2000);
        for (int i = 0; i < 40 && tip.IsVisible && tip.Opacity > 0; i++) await Task.Delay(100);
        Check(!tip.IsVisible || tip.Opacity == 0, "Cover tip did not disappear");
        Buttons(view).Single(button => Equals(button.Content, "更换封面")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(card.CoverPath == manual && model.Preview == manual, "Home cover button failed after the tip");
        await press(0x200);
        await press(1);
        await press(0x1000);
        Check(!menu.IsOpen && Keyboard.FocusedElement is Button { Name: "CancelButton" },
            "Controller did not transfer focus to the confirmation dialog");
        await press(0x2000);
        Check(card.CoverPath == manual && view.IsKeyboardFocused, "B should cancel and return to library");
        var other = model.Selected = model.Cards.First(c => c != card);
        var replacement = Path.Combine(root, "replacement.png");
        File.WriteAllBytes(replacement, WidePng(Colors.Blue));
        foreach (var choice in new[] { null, replacement })
        {
            covers.Enqueue(choice);
            menu.PlacementTarget = tile;
            menu.IsOpen = true;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var change = menu.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "更换封面"));
            change.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            menu.IsOpen = false;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Check(card.CoverPath == (choice ?? manual) && model.Selected == other && other.CoverPath == null,
                "Change cover affected the wrong game or lost the original on cancel");
        }
        Check(new GameHistory(root).Cover(card.Entry.Game) == replacement, "Changed cover was not persisted");
        await Clear();
        Check(Keyboard.FocusedElement is Button { Name: "CancelButton" }, "Expected safe default for manual cover");
        await press(0x1000);
        Check(card.CoverPath == replacement && model.Selected == other, "Cancel changed the cover or selection");
        await Clear();
        await press(1);
        await press(0x1000);
        Check(card.CoverPath == null && File.Exists(replacement) && model.Selected == other, "Wrong manual cover removal");
        covers.Enqueue(manual);
        Buttons(view).Single(button => Equals(button.Content, "更换封面")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(other.CoverPath == manual && model.Preview == manual, "Home cover button changed the wrong game");
    }

    private static byte[] WidePng(Color center)
    {
        // Wide screenshot with distinct side bands so left- or right-aligned cropping fails.
        var pixels = new byte[320 * 120 * 4];
        for (int i = 0; i < pixels.Length; i += 4)
        {
            int x = i / 4 % 320;
            var color = x < 140 ? Colors.Yellow : x >= 180 ? Colors.Lime : center;
            pixels[i] = color.B;
            pixels[i + 1] = color.G;
            pixels[i + 2] = color.R;
            pixels[i + 3] = 255;
        }
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(320, 120, 96, 96, PixelFormats.Bgra32,
            null, pixels, 320 * 4)));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private sealed class TestRunner(GameHistory history) : IGameRunner
    {
        public Task RunAsync(LibraryGame item, GameSimulator simulator, bool resume)
        {
            if (history.Cover(item.Game) != null)
                history.SaveCapturedCover(item.Game, new(CoverQuality.Stable, WidePng(Colors.Blue)), 1);
            history.Played(item.Game.Id);
            return Task.CompletedTask;
        }
    }
}
