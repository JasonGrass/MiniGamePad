using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using GamePad.Controller;
using GamePad.Foundation;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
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

    public MainWindow()
    {
        InitializeComponent();

        // 获取 AppWindow 对象
        var hWnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        WindowId windowId = Win32Interop.GetWindowIdFromWindow(hWnd);
        _appWindow = AppWindow.GetFromWindowId(windowId);

#if !DEBUG
        // 设置全屏
        SetFullScreen(true);
#endif

        this.Activated += OnActivated;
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
