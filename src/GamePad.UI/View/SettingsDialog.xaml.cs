using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using GamePad.Business;
using GamePad.Business.Config;
using GamePad.Business.Game;
using GamePad.Business.Models;
using GamePad.Foundation;
using GamePad.Interactive.ViewModel;
using GamePad.UI.Utils;
using Microsoft.Win32;
using Pad = GamePad.Controller.SimplePadButtonType;

namespace GamePad.UI.View;

public partial class SettingsDialog : Overlay
{
    private readonly GamePadConfigProvider _settings;
    private readonly MainViewModel _model;
    private readonly GamePadConfig _draft;
    private readonly GameSimulator _sim;
    private readonly string? _originalStartupCommand;
    private readonly bool _initialAutoStart;
    private bool _ready;
    private bool _discovered;

    public SettingsDialog(GamePadConfigProvider settings, MainViewModel model, string status, int page)
    {
        _settings = settings;
        _model = model;
        _draft = settings.Edit();
        _sim = _draft.Mesen() ?? new GameSimulator { SimulatorName = "Mesen", SimulatorType = GameSimulatorType.Mesen };
        InitializeComponent();
        BackupList.DataContext = model;
        BackupLockHint.Visibility = model.CanEditLibrary ? Visibility.Collapsed : Visibility.Visible;
        LibraryLocked.IsChecked = _draft.LibraryLocked;
        var app = Assembly.GetEntryAssembly();
        var version = app?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
            ?? app?.GetName().Version?.ToString(3);
        AppVersion.Text = $"版本 {version}";
        try
        {
            _originalStartupCommand = WindowsStartup.Read();
            _initialAutoStart = string.Equals(_originalStartupCommand, WindowsStartup.Command(), StringComparison.OrdinalIgnoreCase);
            AutoStart.IsChecked = _initialAutoStart;
        }
        catch (Exception ex)
        {
            AutoStart.IsEnabled = false;
            AutoStartHint.Text = $"无法读取开机自启动设置。{ex.Message}";
        }
        ShowFolders();
        Exe.Text = _sim.FilePath;
        Recent.Text = _sim.StateCacheFolder;
        Extra.Text = _sim.ExtraArguments;
        Audio.IsChecked = _sim.EnableAudio;
        Fullscreen.IsChecked = _sim.Fullscreen;
        PinWindow.IsChecked = _sim.AlwaysOnTop;
        Ratio.SelectedIndex = _sim.AspectRatio == "NoStretching" ? 1 : 0;

        AutoRestoreFocus.IsChecked = _draft.AutoRestoreFocus;
        LargePreview.IsChecked = _draft.Layout == LibraryLayout.LargePreview;
        CoverGrid.IsChecked = LargePreview.IsChecked != true;
        SetPadStatus(status);
        _ready = true;
        RenderPreview();
        if (settings.Error != null) { ShowNotice(settings.Error); SaveButton.IsEnabled = false; }
        Navigation.SelectedIndex = page;
        Loaded += (_, _) =>
        {
            if (ActualWidth < 810) Pane.Width = new GridLength(72);
            ((ListBoxItem)Navigation.SelectedItem).Focus();
        };
    }

    public void SetPadStatus(string status) => Connection.Text = status;

    private void TogglePane(object sender, RoutedEventArgs e) =>
        Pane.Width = new GridLength(Pane.Width.Value == 72 ? 208 : 72);

    private void Navigate(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready) return;
        for (int i = 0; i < Pages.Children.Count; i++)
            Pages.Children[i].Visibility = i == Navigation.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;
        Scroll.ScrollToTop();
        if (_settings.Error == null) Notice.Text = "";
        if (BackupsTab.IsSelected) LoadBackups();
        if (Navigation.SelectedIndex == 2 && !_discovered && !File.Exists(Exe.Text)) FindMesen();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        // Let the inner confirmation handle Escape without dismissing settings.
        if (Confirmation.Child == null) base.OnPreviewKeyDown(e);
    }

    private void KeyPressed(object sender, KeyEventArgs e)
    {
        if (Confirmation.Child != null) return;
        if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            if (SaveButton.IsEnabled) Save(sender, e);
        }
        else if (e.Key == Key.Enter && Keyboard.FocusedElement is RadioButton option)
        {
            option.IsChecked = true;
            e.Handled = true;
        }
        else if (Navigation.IsKeyboardFocusWithin && e.Key is Key.Enter or Key.Right)
        {
            e.Handled = true;
            Pages.MoveFocus(new(FocusNavigationDirection.First));
        }
    }

    public void OnPad(int slot, Pad key)
    {
        if (Confirmation.Child is ChoiceDialog choice) { choice.OnPad(key); return; }
        LastInput.Text = $"手柄 {slot}    ·    {key}    ·    {DateTime.Now:HH:mm:ss}";
        if (key == Pad.B) { Finish(); return; }
        if (key == Pad.Start) { if (SaveButton.IsEnabled) Save(this, new()); return; }
        if (Navigation.IsKeyboardFocusWithin)
        {
            if (Navigation.SelectedIndex == 3 && key == Pad.A) return;
            if (key is Pad.Up or Pad.Down)
            {
                int index = Math.Clamp(Navigation.SelectedIndex + (key == Pad.Up ? -1 : 1), 0, Navigation.Items.Count - 1);
                Navigation.SelectedIndex = index;
                ((ListBoxItem)Navigation.SelectedItem).Focus();
            }
            else if (key is Pad.Right or Pad.A) Pages.MoveFocus(new(FocusNavigationDirection.First));
            return;
        }
        if (Keyboard.FocusedElement is not UIElement focused) return;
        if (key == Pad.A)
        {
            if (focused is RadioButton radio) radio.IsChecked = true;
            else if (focused is CheckBox check)
            {
                check.IsChecked = check.IsChecked != true;
                check.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
            }
            else if (focused is Button button && button.IsEnabled)
                ((IInvokeProvider)new ButtonAutomationPeer(button)).Invoke();
            else if (focused is ComboBox combo)
                combo.SelectedIndex = (combo.SelectedIndex + 1) % Math.Max(1, combo.Items.Count);
        }
        else if (key is Pad.Left or Pad.Right or Pad.Up or Pad.Down)
        {
            var direction = key switch
            {
                Pad.Left => FocusNavigationDirection.Left, Pad.Right => FocusNavigationDirection.Right,
                Pad.Up => FocusNavigationDirection.Up, _ => FocusNavigationDirection.Down
            };
            focused.MoveFocus(new(direction));
        }
    }

    private void LoadBackups()
    {
        try
        {
            var backups = _model.Backups.List();
            BackupList.ItemsSource = backups;
            EmptyBackups.Visibility = backups.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex) { ShowNotice($"无法列出备份。{ex.Message}"); }
    }

    private void CreateBackup(object sender, RoutedEventArgs e)
    {
        try
        {
            var backup = _model.Backups.Create(BackupName.Text);
            BackupName.Clear();
            ShowNotice($"已备份 {backup.Count} 个收藏。");
            LoadBackups();
            Scroll.ScrollToTop();
        }
        catch (Exception ex) { ShowNotice($"创建备份失败。{ex.Message}"); }
    }

    private async Task<bool> ConfirmBackupAction(Button source, string message, string action)
    {
        var choice = new ChoiceDialog(message, action);
        SettingsBody.IsEnabled = false;
        Confirmation.Child = choice;
        Confirmation.Visibility = Visibility.Visible;
        try { return await choice.Completion == true; }
        finally
        {
            Confirmation.Child = null;
            Confirmation.Visibility = Visibility.Collapsed;
            SettingsBody.IsEnabled = true;
            source.Focus();
        }
    }

    private async void MergeFavorites(object sender, RoutedEventArgs e) => await Restore((Button)sender, true);
    private async void ReplaceFavorites(object sender, RoutedEventArgs e) => await Restore((Button)sender, false);

    private async Task Restore(Button source, bool merge)
    {
        if (source.DataContext is not FavoriteBackup backup || Confirmation.Child != null) return;
        try
        {
            var restore = _model.Backups.PrepareRestore(backup.Id, merge);
            string message = merge
                ? $"合并「{backup.Name}」？将新增 {restore.Added} 个收藏，保留已有收藏。"
                : $"完整还原「{backup.Name}」？将新增 {restore.Added} 个收藏，移除 {restore.Removed} 个收藏。";
            if (!await ConfirmBackupAction(source, message, merge ? "合并恢复" : "完整还原")) return;
            _model.RestoreFavorites(restore);
            ShowNotice($"已恢复收藏，新增 {restore.Added} 个，移除 {restore.Removed} 个。");
        }
        catch (Exception ex) { ShowNotice($"恢复失败。{ex.Message}"); }
    }

    private async void DeleteBackup(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: FavoriteBackup backup } source || Confirmation.Child != null) return;
        try
        {
            if (!await ConfirmBackupAction(source, $"删除备份「{backup.Name}」？当前收藏不会改变。", "删除备份")) return;
            _model.Backups.Delete(backup.Id);
            CreateBackupButton.Focus();
            ShowNotice("已删除备份。");
            LoadBackups();
        }
        catch (Exception ex) { ShowNotice($"删除失败。{ex.Message}"); }
    }

    private void OpenGitHub(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("https://github.com/JasonGrass/MiniGamePad") { UseShellExecute = true });
        }
        catch (Exception ex) { ShowNotice($"无法打开 GitHub。{ex.Message}"); }
    }

    private void OpenLogs(object sender, RoutedEventArgs e)
    {
        try
        {
            var folder = Path.Combine(AppBasePath.GetAppDataFolder(), "Logs");
            Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
        }
        catch (Exception ex) { ShowNotice(ex.Message); }
    }

    private void ShowFolders()
    {
        Folders.Children.Clear();
        foreach (var path in _draft.GameFolders)
        {
            var row = new StackPanel { Margin = new Thickness(0, 14, 0, 6) };
            row.Children.Add(new TextBlock { Text = path, TextWrapping = TextWrapping.Wrap });
            var options = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            var recursive = new CheckBox { Content = "包含子目录", IsChecked = _draft.Recursive(path) };
            recursive.Click += (_, _) =>
            {
                RemoveFlag(path);
                if (recursive.IsChecked != true) _draft.TopLevelOnly.Add(path);
            };
            var remove = new Button { Content = "移除", Margin = new Thickness(20,0,0,0) };
            remove.Click += (_, _) => { _draft.GameFolders.Remove(path); RemoveFlag(path); ShowFolders(); };
            options.Children.Add(recursive);
            options.Children.Add(remove);
            row.Children.Add(options);
            Folders.Children.Add(row);
        }
    }

    private void RemoveFlag(string path) => _draft.TopLevelOnly = _draft.TopLevelOnly
        .Where(p => !string.Equals(path, p, StringComparison.OrdinalIgnoreCase)).ToList();

    private string? PickFolder()
    {
        var picker = new OpenFolderDialog();
        return picker.ShowDialog(Window.GetWindow(this)) == true ? picker.FolderName : null;
    }

    private void AddFolder(object sender, RoutedEventArgs e)
    {
        try
        {
            var path = PickFolder();
            if (path == null) return;
            if (_draft.GameFolders.Any(f => Path.TrimEndingDirectorySeparator(f)
                .Equals(Path.TrimEndingDirectorySeparator(path), StringComparison.OrdinalIgnoreCase)))
            { ShowNotice("此目录已添加。"); return; }
            _draft.GameFolders.Add(path);
            ShowFolders();
        }
        catch (Exception ex) { ShowNotice(ex.Message); }
    }

    private void PickRecent(object sender, RoutedEventArgs e)
    {
        try { if (PickFolder() is string path) Recent.Text = path; }
        catch (Exception ex) { ShowNotice(ex.Message); }
    }

    private void PickExe(object sender, RoutedEventArgs e)
    {
        try
        {
            var picker = new OpenFileDialog { Filter = "Mesen|*.exe" };
            if (picker.ShowDialog(Window.GetWindow(this)) == true) Exe.Text = picker.FileName;
        }
        catch (Exception ex) { ShowNotice(ex.Message); }
    }

    private void Discover(object sender, RoutedEventArgs e) => FindMesen();

    private async void FindMesen()
    {
        _discovered = true;
        DiscoverButton.IsEnabled = false;
        try
        {
            var exe = Exe.Text;
            var paths = _draft.GameFolders.ToArray();
            var choices = await Task.Run(() => Mesen.Discover(exe, paths));
            if (!IsVisible && !IsLoaded) return;
            Candidates.ItemsSource = choices;
            Candidates.Visibility = choices.Length > 1 ? Visibility.Visible : Visibility.Collapsed;
            if (choices.Length == 0) ShowNotice("未找到 Mesen，请浏览选择程序。");
            else if (choices.Length == 1 && Exe.Text == exe) { Exe.Text = choices[0]; Notice.Text = ""; }
            else ShowNotice("请选择要使用的 Mesen 版本。");
        }
        catch (Exception ex) { ShowNotice(ex.Message); }
        finally { DiscoverButton.IsEnabled = true; }
    }

    private void CandidateChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Candidates.SelectedItem is string path) { Exe.Text = path; Notice.Text = ""; }
    }

    private void ExeChanged(object sender, TextChangedEventArgs e)
    {
        if (!_ready) return;
        RenderPreview();
    }
    private void OptionChanged(object sender, RoutedEventArgs e) => RenderPreview();
    private void RatioChanged(object sender, SelectionChangedEventArgs e) => RenderPreview();
    private void UpdatePreview(object sender, TextChangedEventArgs e) => RenderPreview();

    private void ReadInputs()
    {
        _sim.FilePath = Exe.Text.Trim().Trim('"');
        _sim.StateCacheFolder = Recent.Text.Trim().Trim('"');
        _sim.EnableAudio = Audio.IsChecked == true;
        _sim.Fullscreen = Fullscreen.IsChecked == true;
        _sim.AlwaysOnTop = PinWindow.IsChecked == true;
        _sim.AspectRatio = (string)((ComboBoxItem)Ratio.SelectedItem).Tag;
        _sim.ExtraArguments = Extra.Text.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
    }

    private void RenderPreview()
    {
        if (!_ready) return;
        try
        {
            ReadInputs();
            Inferred.Text = Mesen.RecentFolder(_sim);
            var args = Mesen.BuildStart(_sim, "示例游戏.nes", false).ArgumentList;
            Preview.Text = string.Join(" ", args.Select(arg => arg.Contains(' ') ? "\"" + arg + "\"" : arg));
        }
        catch (Exception ex) { Preview.Text = ex.Message; }
    }

    private void Save(object sender, RoutedEventArgs args)
    {
        try
        {
            _draft.AutoRestoreFocus = AutoRestoreFocus.IsChecked == true;
            _draft.LibraryLocked = LibraryLocked.IsChecked == true;
            _draft.Layout = LargePreview.IsChecked == true ? LibraryLayout.LargePreview : LibraryLayout.CoverGrid;
            ReadInputs();
            if (_sim.FilePath.Length != 0 && _sim.FilePath != _settings.Current.Mesen()?.FilePath &&
                (!File.Exists(_sim.FilePath) ||
                !Path.GetExtension(_sim.FilePath).Equals(".exe", StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("请选择有效的 Mesen 可执行文件，或留空稍后配置。");
            if (_sim.StateCacheFolder.Length > 0 && !Path.IsPathFullyQualified(_sim.StateCacheFolder))
                throw new ArgumentException("请填写最近进度目录的完整路径。");
            Mesen.BuildStart(_sim, "示例游戏.nes", false);
            if (!_draft.Simulators.Contains(_sim)) _draft.Simulators.Add(_sim);

            SaveSettings();
            Finish(true);
        }
        catch (Exception ex) { ShowNotice(ex.Message); }
    }

    private void SaveSettings()
    {
        bool enabled = AutoStart.IsChecked == true;
        bool changed = enabled != _initialAutoStart;
        if (changed)
        {
            try { WindowsStartup.Write(enabled ? WindowsStartup.Command() : null); }
            catch (Exception ex) { throw new IOException($"无法更改开机自启动设置。{ex.Message}", ex); }
        }

        try { _settings.Save(_draft); }
        catch when (changed)
        {
            WindowsStartup.Write(_originalStartupCommand);
            throw;
        }
    }

    private void ShowNotice(string message) => Notice.Text = message;
}
