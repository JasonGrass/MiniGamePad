using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using GamePad.Controller;
using GamePad.Controller.Watcher;
using GamePad.Foundation;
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

public sealed partial class MainView : UserControl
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
    }

    private void OnAButtonPress()
    {
        var element = FocusManager.GetFocusedElement(this.XamlRoot);
        if (element is GridViewItem)
        {
            this.ViewModel.StartGame();
        }
    }

    private void SearchButton_OnClick(object sender, RoutedEventArgs e)
    {
        IsSearchInputVisible = !IsSearchInputVisible;
    }

    private void FocusManagerOnGotFocus(object sender, FocusManagerGotFocusEventArgs e)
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
}
