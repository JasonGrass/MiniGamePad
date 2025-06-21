using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using GamePad.Controller;
using GamePad.Interactive.ViewModel;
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

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace GamePad.UI.View;

public sealed partial class MainView : UserControl
{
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
        InitializeComponent();
        this.DataContext = new MainViewModel();

        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        new XPadKeyboardListener().Run();
    }

    private void SearchButton_OnClick(object sender, RoutedEventArgs e)
    {
        IsSearchInputVisible = !IsSearchInputVisible;
    }
}
