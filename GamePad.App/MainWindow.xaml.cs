using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using GamePad.Business;
using GamePad.Controller;
using GamePad.Controller.Watcher;
using GamePad.Foundation;
using GamePad.Interactive.Utils;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Serilog;
using Windows.Foundation;
using Windows.Foundation.Collections;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace GamePad.App;

/// <summary>
/// An empty window that can be used on its own or navigated to within a Frame.
/// </summary>
public sealed partial class MainWindow : Window
{
    private readonly AppWindow? _appWindow;
    private DateTime _lastPressHomeButtonTime = DateTime.MinValue;

    public MainWindow()
    {
        InitializeComponent();

        // 获取 AppWindow 对象
        var hWnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        WindowId windowId = Win32Interop.GetWindowIdFromWindow(hWnd);
        _appWindow = AppWindow.GetFromWindowId(windowId);

        // 设置全屏
        SetFullScreen(true);

        this.Activated += OnActivated;

        // 监听键盘按下
        this.Content.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(KeyEventHandler), true);

        // 监听手柄按键事件
        AppContainer.GetService<XPadKeyboardListener>().XPadKeyPressed += OnXPadKeyPressed;

        KeepWindowFocusFor(5); // 保持窗口激活状态5秒
    }

    private void KeepWindowFocusFor(int seconds)
    {
        // 创建一个定时器，每100毫秒激活一次窗口
        DispatcherTimer focusTimer = new DispatcherTimer();
        focusTimer.Interval = TimeSpan.FromMilliseconds(200);

        DateTime endTime = DateTime.Now.AddSeconds(seconds);

        focusTimer.Tick += (s, e) =>
        {
            // 每次触发都激活窗口并置顶
            this.Activate();
            _appWindow?.MoveInZOrderAtTop();

            ForeWindowHelper.MakeWindowTopmostAndFocus(this);

            // 检查是否已经达到指定的持续时间
            if (DateTime.Now >= endTime)
            {
                (s as DispatcherTimer)?.Stop();
                ForeWindowHelper.CancelTopmost(this);
            }
        };

        // 启动定时器
        focusTimer.Start();
    }

    private void OnXPadKeyPressed(object? sender, XPadKeyPressContext e)
    {
        if (e.SimplePadButtonType == SimplePadButtonType.Home)
        {
            // 双击 Home 键
            if (DateTime.Now - _lastPressHomeButtonTime < TimeSpan.FromSeconds(3))
            {
                HandleHomeDoubleClick();
            }

            _lastPressHomeButtonTime = DateTime.Now;
        }
    }

    private void HandleHomeDoubleClick()
    {
        Log.Information("HandleHomeDoubleClick");
        AppContainer.GetService<GameRunner>().KillAllGame();

        AppContainer
            .GetService<IDispatcherHelper>()
            .Invoke(() =>
            {
                this.Activate();
                _appWindow?.MoveInZOrderAtTop();
                _appWindow?.Show(true);
                this.Activate();
            });

        ForeWindowHelper.MakeWindowTopmostAndFocus(this);
        Task.Delay(1000)
            .ContinueWith(_ =>
            {
                ForeWindowHelper.CancelTopmost(this);
            });
    }

    private void KeyEventHandler(object sender, KeyRoutedEventArgs e)
    {
        MainView.OnWindowKeyDown(e);
    }

    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        if (args.WindowActivationState == WindowActivationState.Deactivated)
        {
            AppContainer.GetService<XPadKeyboardListener>().Detach();
        }
        else
        {
            AppContainer.GetService<XPadKeyboardListener>().Attach();
        }
    }

    public void SetFullScreen(bool fullScreen)
    {
        if (_appWindow != null)
        {
            if (fullScreen)
            {
                // 保存当前窗口大小位置（如果需要恢复）
                // m_AppWindow.SaveCurrentSize(); // 不是真实 API，仅为示例

                // 进入全屏模式
                _appWindow.SetPresenter(AppWindowPresenterKind.FullScreen);
            }
            else
            {
                // 退出全屏模式，恢复默认模式
                _appWindow.SetPresenter(AppWindowPresenterKind.Default);
            }
        }
    }
}
