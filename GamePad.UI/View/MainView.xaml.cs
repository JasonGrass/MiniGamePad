using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using GamePad.Controller;
using GamePad.Controller.Watcher;
using GamePad.Foundation;
using GamePad.Interactive.Models;
using GamePad.Interactive.Utils;
using GamePad.Interactive.ViewModel;
using GamePad.UI.Utils;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.System;
using Windows.UI.Core;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace GamePad.UI.View;

public sealed partial class MainView : UserControl, IMessageBoxHelper
{
    private readonly XPadKeyboardListener _keyboardListener;

    private MainViewModel ViewModel { get; }

    /// <summary>
    /// 标识 IsSearchInputVisible 依赖属性
    /// </summary>
    public static readonly DependencyProperty IsSearchInputVisibleProperty =
        DependencyProperty.Register(
            nameof(IsSearchInputVisible),
            typeof(bool),
            typeof(MainView),
            new PropertyMetadata(false)
        );

    /// <summary>
    /// 获取或设置搜索框是否可见
    /// </summary>
    public bool IsSearchInputVisible
    {
        get => (bool)GetValue(IsSearchInputVisibleProperty);
        set => SetValue(IsSearchInputVisibleProperty, value);
    }

    public MainView()
    {
        ViewModel = new MainViewModel();
        _keyboardListener = AppContainer.GetService<XPadKeyboardListener>();

        InitializeComponent();
        this.DataContext = ViewModel;

        _keyboardListener.XPadKeyPressed += OnXPadKeyPressed;
        Loaded += OnLoaded;

        ViewStartup.MessageBoxHelper = this;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _keyboardListener.Run();
        GameCardGridView.Focus(FocusState.Keyboard);

        FocusManager.GotFocus += FocusManagerOnGotFocus;
    }

    public void OnWindowKeyDown(KeyRoutedEventArgs args)
    {
        if (args.Key is VirtualKey.Up or VirtualKey.Down or VirtualKey.Left or VirtualKey.Right)
        {
            TryFocus();
        }
        UpdateSelectedText();
    }

    private void OnXPadKeyPressed(object sender, XPadKeyPressContext e)
    {
        if (e.SimplePadButtonType != SimplePadButtonType.None)
        {
            TryFocus();
        }

        // 如果是手柄的方向键按下，则模拟触发键盘的方向键按下事件
        if (e.SimplePadButtonType == SimplePadButtonType.Left)
        {
            KeyboardSimulator.SimulateKeyPress(VirtualKey.Left);
        }
        else if (e.SimplePadButtonType == SimplePadButtonType.Right)
        {
            KeyboardSimulator.SimulateKeyPress(VirtualKey.Right);
        }
        else if (e.SimplePadButtonType == SimplePadButtonType.Up)
        {
            KeyboardSimulator.SimulateKeyPress(VirtualKey.Up);
        }
        else if (e.SimplePadButtonType == SimplePadButtonType.Down)
        {
            KeyboardSimulator.SimulateKeyPress(VirtualKey.Down);
        }

        AppContainer
            .GetService<IDispatcherHelper>()
            .Invoke(() =>
            {
                if (e.SimplePadButtonType == SimplePadButtonType.A)
                {
                    OnAButtonPress();
                }
            });

        UpdateSelectedText();
    }

    private void OnAButtonPress()
    {
        var element = FocusManager.GetFocusedElement(this.XamlRoot);
        if (element is GridViewItem)
        {
            this.ViewModel.StartGame();
        }

        if (element is Button button)
        {
            ActiveButton(button);
        }
    }

    private void SearchButton_OnClick(object? sender, RoutedEventArgs e)
    {
        IsSearchInputVisible = !IsSearchInputVisible;
    }

    private void FocusManagerOnGotFocus(object? sender, FocusManagerGotFocusEventArgs e)
    {
        var element = FocusManager.GetFocusedElement(this.XamlRoot);
        if (element == null)
        {
            return;
        }

        if (element is not GridViewItem gridViewItem)
        {
            // 如果当前焦点元素是 GridViewItem，则将其选中
            GameCardGridView.SelectedItem = null;
        }
        else
        {
            GameCardGridView.SelectedItem = gridViewItem.Content;
        }

        UpdateSelectedText();
    }

    private void TryFocus()
    {
        AppContainer
            .GetService<IDispatcherHelper>()
            .Invoke(() =>
            {
                if (!this.IsLoaded)
                {
                    return;
                }

                var element = FocusManager.GetFocusedElement(this.XamlRoot);
                if (element is null or ScrollViewer)
                {
                    GameCardGridView.Focus(FocusState.Keyboard);
                }
            });
    }

    private void ActiveButton(Button button)
    {
        // 如果当前焦点元素是 Button，则触发其 Click 事件
        button.Command?.Execute(button.CommandParameter);

        // 如果Button没有使用Command，则直接触发Click事件
        if (button.Command == null)
        {
            // 如果没有 Command，使用 UI 自动化
            var peer =
                Microsoft.UI.Xaml.Automation.Peers.FrameworkElementAutomationPeer.CreatePeerForElement(
                    button
                );
            if (peer is Microsoft.UI.Xaml.Automation.Peers.ButtonAutomationPeer buttonPeer)
            {
                buttonPeer.Invoke();
            }
        }
    }

    private async void CloseButton_OnClick(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            Title = "退出确认",
            Content = "确定要退出应用程序吗？",
            PrimaryButtonText = "是",
            CloseButtonText = "否",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = this.XamlRoot,
        };

        var result = await dialog.ShowAsync();

        if (result == ContentDialogResult.Primary)
        {
            Application.Current.Exit();
        }
    }

    private async void ShutdownSystemButton_OnClick(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            Title = "确认关机",
            Content = "确定要关闭电脑吗？",
            PrimaryButtonText = "是",
            CloseButtonText = "否",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = this.XamlRoot,
        };

        var result = await dialog.ShowAsync();

        if (result == ContentDialogResult.Primary)
        {
            try
            {
                System.Diagnostics.Process.Start("shutdown", "/s /t 0");
            }
            catch (Exception ex)
            {
                var errorDialog = new ContentDialog
                {
                    Title = "关机失败",
                    Content = $"无法执行关机操作: {ex.Message}",
                    CloseButtonText = "确定",
                    XamlRoot = this.XamlRoot,
                };

                await errorDialog.ShowAsync();
            }
        }
    }

    public async Task<MessageBoxResult> ShowMessageBox(
        string message,
        string title,
        MessageBoxOption option
    )
    {
        var messageBoxType = option.MessageBoxType;

        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            XamlRoot = this.XamlRoot,
        };
        switch (messageBoxType)
        {
            case MessageBoxType.Ok:
            case MessageBoxType.None:
                dialog.CloseButtonText = option.CloseButtonText ?? "确定";
                break;
            case MessageBoxType.OkCancel:
                dialog.PrimaryButtonText = option.PrimaryButtonText ?? "确定";
                dialog.CloseButtonText = option.CloseButtonText ?? "取消";
                break;
            case MessageBoxType.YesNo:
                dialog.PrimaryButtonText = option.PrimaryButtonText ?? "是";
                dialog.CloseButtonText = option.CloseButtonText ?? "否";
                break;
            case MessageBoxType.YesNoCancel:
                dialog.PrimaryButtonText = option.PrimaryButtonText ?? "是";
                dialog.SecondaryButtonText = option.SecondaryButtonText ?? "否";
                dialog.CloseButtonText = option.CloseButtonText ?? "取消";
                break;
            default:
                dialog.CloseButtonText = "操作无效";
                break;
        }

        var result = await dialog.ShowAsync();

        return result switch
        {
            ContentDialogResult.Primary => MessageBoxResult.Ok,
            ContentDialogResult.Secondary => MessageBoxResult.No,
            ContentDialogResult.None => MessageBoxResult.Cancel,
            _ => MessageBoxResult.None,
        };
    }

    private void UpdateSelectedText()
    {
        AppContainer
            .GetService<IDispatcherHelper>()
            .Invoke(() =>
            {
                if (!this.IsLoaded)
                {
                    return;
                }

                var element = FocusManager.GetFocusedElement(this.XamlRoot);

                if (element is GridViewItem gridViewItem)
                {
                    if (gridViewItem.Content is GameCardViewObject gameCard)
                    {
                        CurrentSelectedTipTxt.Text = "选中游戏：" + gameCard.Descriptor.Name;
                    }
                    else
                    {
                        CurrentSelectedTipTxt.Text = "未选中游戏";
                    }
                }
                else if (element is Button button)
                {
                    CurrentSelectedTipTxt.Text = button.Content as string ?? "";
                }
                else
                {
                    CurrentSelectedTipTxt.Text = "";
                }
            });
    }
}
