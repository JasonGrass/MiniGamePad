using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using GamePad.Controller;
using GamePad.Controller.Watcher;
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

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace GamePad.UI.View;

public sealed partial class MainView : UserControl
{
    private readonly XPadKeyboardListener _keyboardListener;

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
        _keyboardListener = new XPadKeyboardListener();

        InitializeComponent();
        this.DataContext = new MainViewModel();

        Loaded += OnLoaded;
        _keyboardListener.XPadKeyPressed += OnXPadKeyPressed;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _keyboardListener.Run();
    }

    private void OnXPadKeyPressed(object sender, XPadKeyPressContext e)
    {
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
    }

    private void SearchButton_OnClick(object sender, RoutedEventArgs e)
    {
        IsSearchInputVisible = !IsSearchInputVisible;
    }
}
