using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using GamePad.Business.Config;
using GamePad.Controller;
using GamePad.Foundation;
using GamePad.Interactive.Models;
using GamePad.Interactive.ViewModel;
using GamePad.UI.Utils;
using Microsoft.Win32;
using Serilog;
using Pad = GamePad.Controller.SimplePadButtonType;

namespace GamePad.UI.View;

public partial class MainView : UserControl
{
    public event EventHandler? ShutdownRequested;

    private readonly MainViewModel _vm;
    private readonly GamePadConfigProvider _settings;
    private readonly Func<string?> _pickCover;
    private readonly Func<Window, bool> _onCurrentDesktop;
    private readonly FocusRecoveryLog _focusLog = new(Log.Logger);
    private Overlay? _dialog;
    private ContextMenu? _gameMenu;
    private int _columns = 1;
    private bool _launching;
    private bool Large => _settings.Current.Layout == LibraryLayout.LargePreview;
    private Window Host => Window.GetWindow(this);

    public MainView(MainViewModel model, GamePadConfigProvider settings, Func<string?>? pickCover = null,
        Func<Window, bool>? onCurrentDesktop = null)
    {
        _vm = model;
        _settings = settings;
        _pickCover = pickCover ?? PickCover;
        _onCurrentDesktop = onCurrentDesktop ?? new VirtualDesktop().IsCurrent;
        InitializeComponent();
        DataContext = model;
        model.PropertyChanged += (_, e) =>
        {
            switch (e.PropertyName)
            {
                case nameof(model.Cards): FillRows(); break;
                case nameof(model.Selected): Reveal(); break;
                case nameof(model.Busy):
                case nameof(model.Error): UpdateState(); break;
            }
        };
        var clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
        clock.Tick += (_, _) => Clock.Text = DateTime.Now.ToString("HH:mm");
        var focusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        focusTimer.Tick += (_, _) => RestoreFullScreenFocus();
        Clock.Text = DateTime.Now.ToString("HH:mm");
        Loaded += async (_, _) =>
        {
            clock.Start();
            focusTimer.Start();
            ApplyLayout();
            if (_onCurrentDesktop(Host)) Focus();
            await model.RefreshAsync(first: true);
            Reveal();
        };
        Unloaded += (_, _) =>
        {
            clock.Stop();
            focusTimer.Stop();
            _focusLog.Reset();
        };
        UpdateState();
    }

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    // WPF can report IsActive even when Windows denied a foreground request.
    private static bool IsForeground(Window window)
    {
        var foreground = GetForegroundWindow();
        return foreground != 0 && foreground == new WindowInteropHelper(window).Handle;
    }

    public bool TryActivateOnCurrentDesktop()
    {
        if (Host is not { IsVisible: true, IsEnabled: true } window ||
            window.WindowState == WindowState.Minimized || !_onCurrentDesktop(window)) return false;
        window.Activate();
        return true;
    }

    private void RestoreFullScreenFocus()
    {
        // WPF file and folder pickers run a nested modal loop that still dispatches timer ticks.
        var window = Host;
        if (!_settings.Current.AutoRestoreFocus || _vm.Running || ComponentDispatcher.IsThreadModal ||
            window is not { WindowStyle: WindowStyle.None, WindowState: WindowState.Maximized,
                IsVisible: true, IsEnabled: true })
        {
            _focusLog.Reset();
            return;
        }

        if (IsForeground(window))
        {
            _focusLog.Foreground(attempted: false);
            return;
        }

        if (!TryActivateOnCurrentDesktop())
        {
            _focusLog.Reset();
            return;
        }
        if (IsForeground(window)) _focusLog.Foreground(attempted: true);
        else _focusLog.Failed(Environment.TickCount64);
    }

    private void ApplyLayout()
    {
        ChangeCoverButton.IsEnabled = _vm.CanEditLibrary;
        EditHints.Text = _vm.CanEditLibrary ? "RB / RT 菜单　 X 收藏" : "收藏与封面已锁定";
        bool large = Large;
        SideColumn.Width = large ? new GridLength(0) : new GridLength(.66, GridUnitType.Star);
        Grid.SetRow(Details, large ? 0 : 1);
        Grid.SetColumn(Details, large ? 0 : 1);
        Details.Margin = large ? new Thickness(6, 0, 6, 12) : new Thickness(20, 6, 0, 6);
        DetailsRow.Height = large ? new GridLength(0) : GridLength.Auto;
        InfoColumn.Width = large ? new GridLength(.95, GridUnitType.Star) : new GridLength(0);
        Grid.SetRow(Info, large ? 0 : 1);
        Grid.SetColumn(Info, large ? 1 : 0);
        Info.VerticalAlignment = large ? VerticalAlignment.Center : VerticalAlignment.Stretch;
        Info.Margin = large ? new Thickness(30, 0, 15, 0) : new Thickness(2, 18, 2, 2);
        GameTitle.FontSize = large ? 36 : 26;
        ResizeCards();
        Log.Information("Library layout {Layout}", _settings.Current.Layout);
    }

    private void BodyResized(object sender, SizeChangedEventArgs e) => ResizeCards();

    private void ResizeCards()
    {
        if (Body.ActualWidth < 1) return;
        double width = Body.ActualWidth / (Large ? 1 : 1.66);
        int columns = (int)Math.Clamp(Math.Round(width / (Large ? 210 : 245)), Large ? 4 : 2, Large ? 9 : 6);
        double height = Math.Max(68, (Math.Floor(width / columns) - 24) * .75);
        if (Large)
        {
            height = Math.Min(height, Math.Max(68, Body.ActualHeight * .43 - 65));
            HeroRow.Height = new GridLength(Math.Max(0, Body.ActualHeight - height - 68));
        }
        else HeroRow.Height = new GridLength(0);
        Resources["CoverHeight"] = height;
        if (_columns != columns)
        {
            _columns = columns;
            FillRows();
        }
        Dispatcher.InvokeAsync(Reveal, DispatcherPriority.Loaded);
    }

    private void FillRows()
    {
        if (_gameMenu != null) _gameMenu.IsOpen = false;
        Library.Tag = _columns;
        Library.ItemsSource = _vm.Cards.Chunk(_columns).ToArray();
        UpdateState();
        Reveal();
    }

    private void Reveal()
    {
        UpdateState();
        if (_vm.Selected == null) return;
        int index = _vm.Cards.IndexOf(_vm.Selected);
        if (index >= 0 && index / _columns < Library.Items.Count)
            Library.ScrollIntoView(Library.Items[index / _columns]);
    }

    private void UpdateState()
    {
        Details.Visibility = _vm.Selected == null ? Visibility.Collapsed : Visibility.Visible;
        Caption.Visibility = string.IsNullOrWhiteSpace(_vm.Selected?.Caption) ? Visibility.Collapsed : Visibility.Visible;
        Empty.Visibility = _vm.Cards.Count == 0 && !_vm.Busy ? Visibility.Visible : Visibility.Collapsed;
        EmptyLabel.Text = string.IsNullOrWhiteSpace(Search.Text) ? "添加游戏目录，开始游玩" : "没有匹配的游戏";
        Warning.Visibility = _vm.Error.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    public void SetPadStatus(string status)
    {
        PadStatus.Text = status;
        if (_dialog is SettingsDialog settings) settings.SetPadStatus(status);
    }

    public void OnPad(int slot, Pad key)
    {
        var window = Host;
        if (!window.IsActive || !window.IsEnabled || !IsForeground(window))
        {
            if (key is Pad.A or Pad.Start)
                Log.Information("XInput slot {Slot} {Key} ignored, window inactive or picker open", slot, key);
            return;
        }
        if (_dialog != null)
        {
            Log.Information("XInput slot {Slot} {Key} -> {Dialog}", slot, key, _dialog.GetType().Name);
            if (_dialog is SettingsDialog settings) settings.OnPad(slot, key);
            if (_dialog is ChoiceDialog choice) choice.OnPad(key);
            return;
        }
        Log.Information("XInput slot {Slot} {Key} -> {Target}", slot, key,
            Toolbar.IsKeyboardFocusWithin ? "toolbar" : "library");
        Handle(key);
    }

    public void OnKeyboard(KeyEventArgs e)
    {
        if (_vm.Running || _dialog != null || _gameMenu != null || e.Handled) return;
        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.F)
        {
            Search.Focus();
            Search.SelectAll();
            e.Handled = true;
            return;
        }
        if (Keyboard.Modifiers != ModifierKeys.None) return;
        if (Search.IsKeyboardFocused && e.Key is Key.Left or Key.Right) return;
        if (e.Key == Key.Enter && Keyboard.FocusedElement is Button) return;
        if (e.Key == Key.F5) { e.Handled = true; if (!e.IsRepeat) RefreshClicked(this, e); return; }
        var key = e.Key switch
        {
            Key.Left => Pad.Left, Key.Right => Pad.Right, Key.Down => Pad.Down, Key.Up => Pad.Up,
            Key.Enter => Pad.A, Key.Escape => Pad.B, Key.F2 => Pad.Start,
            _ => Pad.None
        };
        if (key == Pad.None) return;
        e.Handled = true;
        if (e.IsRepeat && key is Pad.A or Pad.Start or Pad.B) return;
        Log.Information("Keyboard {Key} -> library", e.Key);
        Handle(key);
    }

    private void Handle(Pad key)
    {
        if (_launching || _vm.Running) return;
        if (_gameMenu is { IsOpen: true } menu)
        {
            HandleMenu(menu, key);
            return;
        }
        if (key is Pad.RB or Pad.RT)
        {
            if (_vm.CanEditLibrary && !Toolbar.IsKeyboardFocusWithin && _vm.Selected is { } card) OpenGameMenu(card);
            return;
        }
        if (key == Pad.X)
        {
            if (!Toolbar.IsKeyboardFocusWithin && _vm.Selected != null)
                _vm.ToggleFavorite(_vm.Selected);
            return;
        }
        if (key == Pad.Start) { OpenSettings(); return; }
        if (key == Pad.Y)
        {
            PowerButton.Focus();
            return;
        }
        if (Toolbar.IsKeyboardFocusWithin && Keyboard.FocusedElement is Button tool)
        {
            switch (key)
            {
                case Pad.A:
                    tool.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    break;
                case Pad.Left or Pad.Right:
                    tool.MoveFocus(new(key == Pad.Left ? FocusNavigationDirection.Left : FocusNavigationDirection.Right));
                    break;
                case Pad.Down or Pad.B:
                    Focus();
                    Reveal();
                    break;
            }
            return;
        }
        Focus();
        switch (key)
        {
            case Pad.A:
                if (_vm.Selected != null) Launch(_vm.Selected);
                else if (_vm.Cards.Count == 0 && !_vm.Busy && Search.Text.Length == 0) OpenSettings(1);
                break;
            case Pad.B: Search.Clear(); Reveal(); break;
            case Pad.Left or Pad.Right or Pad.Up or Pad.Down:
                int current = _vm.Selected == null ? -1 : _vm.Cards.IndexOf(_vm.Selected);
                if (key == Pad.Up && current < _columns)
                {
                    PowerButton.Focus();
                    return;
                }
                int next = LibraryNavigation.Move(current, _vm.Cards.Count, _columns, key);
                if (next >= 0) _vm.Selected = _vm.Cards[next];
                Log.Information("Library index {Before} -> {After}, columns={Columns}, count={Count}",
                    current, next, _columns, _vm.Cards.Count);
                break;
        }
    }

    private void SearchChanged(object sender, TextChangedEventArgs e)
    {
        Watermark.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
        _vm.Filter(Search.Text);
    }

    private async void RefreshClicked(object sender, RoutedEventArgs e)
    {
        Focus();
        await _vm.RefreshAsync(force: true);
    }

    private async Task<bool?> ShowModal(Overlay dialog)
    {
        var previousTool = Toolbar.IsKeyboardFocusWithin ? Keyboard.FocusedElement as Button : null;
        _dialog = dialog;
        Surface.IsEnabled = false;
        Shade.Child = dialog;
        Shade.Visibility = Visibility.Visible;
        try { return await dialog.Completion; }
        finally
        {
            Shade.Child = null;
            Shade.Visibility = Visibility.Collapsed;
            Surface.IsEnabled = true;
            _dialog = null;
            if (previousTool?.Focus() != true) Focus();
        }
    }

    private void SettingsClicked(object sender, RoutedEventArgs e) => OpenSettings();
    private void FoldersClicked(object sender, RoutedEventArgs e) => OpenSettings(1);

    private async void OpenSettings(int page = 0)
    {
        if (_dialog != null || _vm.Running) return;
        try
        {
            if (await ShowModal(new SettingsDialog(_settings, _vm, PadStatus.Text, page)) == true)
            {
                ApplyLayout();
                await _vm.RefreshAsync();
                Reveal();
            }
        }
        catch (Exception ex) { _vm.Error = ex.Message; }
    }

    private string? PickCover()
    {
        var picker = new OpenFileDialog { Filter = "图片|*.jpg;*.jpeg;*.png;*.bmp" };
        return picker.ShowDialog(Host) == true ? picker.FileName : null;
    }

    private void CoverClicked(object sender, RoutedEventArgs e)
    {
        var card = sender is MenuItem item ? item.DataContext as GameCardViewObject : _vm.Selected;
        if (card == null || _vm.Running || !_vm.CanEditLibrary || _dialog != null) return;
        try
        {
            if (_gameMenu != null) _gameMenu.IsOpen = false;
            if (_pickCover() is { } path) _vm.SetCover(card, path);
        }
        catch (Exception ex) { _vm.Error = ex.Message; }
        finally { Focus(); }
    }

    private void CardClicked(object sender, RoutedEventArgs e)
    {
        _vm.Selected = (GameCardViewObject)((Button)sender).DataContext;
        Focus();
    }

    private void OpenGameMenu(GameCardViewObject card)
    {
        // The selected row may have been virtualized since the last input.
        Reveal();
        Library.UpdateLayout();
        if (FindTile(Library) is not { ContextMenu: { } menu } tile) return;
        menu.PlacementTarget = tile;
        menu.Placement = PlacementMode.Right;
        menu.IsOpen = true;

        Button? FindTile(DependencyObject parent)
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is Button button && button.DataContext == card) return button;
                if (FindTile(child) is { } match) return match;
            }
            return null;
        }
    }

    private void GameMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (!_vm.CanEditLibrary) e.Handled = true;
    }

    private void GameMenuOpened(object sender, RoutedEventArgs e)
    {
        _gameMenu = (ContextMenu)sender;
        if (_gameMenu.Placement == PlacementMode.Right) _gameMenu.Focus();
    }

    private void GameMenuClosed(object sender, RoutedEventArgs e)
    {
        var menu = (ContextMenu)sender;
        if (_gameMenu == menu) _gameMenu = null;
        // Restore pointer placement for the next mouse right-click.
        if (menu.Placement != PlacementMode.Right) return;
        menu.ClearValue(ContextMenu.PlacementProperty);
        menu.ClearValue(ContextMenu.PlacementTargetProperty);
    }

    private void HandleMenu(ContextMenu menu, Pad key)
    {
        if (key == Pad.B)
        {
            menu.IsOpen = false;
            Focus();
            return;
        }
        var items = menu.Items.OfType<MenuItem>().Where(item => item.IsEnabled).ToArray();
        if (items.Length == 0) return;
        int index = Array.FindIndex(items, item => item.IsHighlighted);
        if (key == Pad.A && index >= 0)
        {
            if (items[index].Name == "ChangeCoverAction")
            {
                menu.IsOpen = false;
                Focus();
                CoverTip.BeginAnimation(OpacityProperty, (AnimationTimeline)Resources["TipFade"]);
                return;
            }
            items[index].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            menu.IsOpen = false;
        }
        else if (key is Pad.Up or Pad.Down or Pad.Left or Pad.Right)
        {
            int step = key is Pad.Up or Pad.Left ? -1 : 1;
            if (index < 0 && step < 0) index = 0;
            items[(index + step + items.Length) % items.Length].Focus();
        }
    }

    private void FavoriteClicked(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: GameCardViewObject card })
            _vm.ToggleFavorite(card);
    }

    private async void ClearCoverClicked(object sender, RoutedEventArgs e)
    {
        if (_dialog != null || _vm.Running || !_vm.CanEditLibrary ||
            sender is not MenuItem { DataContext: GameCardViewObject card }) return;
        try
        {
            if (_vm.HasUserCover(card) && await ShowModal(new ChoiceDialog(
                $"确定清除《{card.Name}》的手动封面吗？原图文件会保留。", "清除封面")) != true) return;
            _vm.ClearCover(card);
        }
        catch (Exception ex) { _vm.Error = "清除封面失败。" + ex.Message; }
    }

    private void CardDoubleClicked(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) Launch((GameCardViewObject)((Button)sender).DataContext);
    }

    private void PlayClicked(object sender, RoutedEventArgs e) => Launch(_vm.Selected);

    private async void Launch(GameCardViewObject? card)
    {
        if (card == null || _launching || _dialog != null) return;
        if (!File.Exists(_settings.Current.Mesen()?.FilePath)) { OpenSettings(2); return; }
        _launching = true;
        try
        {
            bool resume = _vm.CanResume(card);
            if (resume)
            {
                var result = await ShowModal(new ChoiceDialog(card.Name, "继续上次的进度", "重新开始"));
                if (result == null) return;
                resume = result.Value;
            }
            Log.Information("Launching game {GameId}, resume={Resume}", card.Id, resume);
            await _vm.StartAsync(card, resume);
            TryActivateOnCurrentDesktop();
        }
        catch (Exception ex) { _vm.Error = ex.Message; Log.Warning(ex, "Launch failed"); }
        finally
        {
            _launching = false;
            if (Host is { } window && IsForeground(window) && _onCurrentDesktop(window)) Focus();
            Reveal();
        }
    }

    private async void PowerClicked(object sender, RoutedEventArgs e)
    {
        var choice = await ShowModal(new ChoiceDialog("电源", "退出 GamePad", "关闭电脑"));
        if (choice == true) Host.Close();
        else if (choice == false && await ShowModal(new ChoiceDialog("确定要关闭电脑吗？", "确认关机")) == true)
        {
            ShutdownRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
