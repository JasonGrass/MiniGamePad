using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using CommunityToolkit.Mvvm.ComponentModel;
using GamePad.Foundation;
using GamePad.Interactive.Utils;
using Timer = System.Timers.Timer;

namespace GamePad.Interactive.ViewModel;

public partial class MainViewModel : ObservableObject
{
    private readonly Timer _timer;

    [ObservableProperty]
    private string _currentTime = DateTime.Now.ToString("HH:mm");

    public MainViewModel()
    {
        _timer = new Timer(1000);
        _timer.Elapsed += TimerOnElapsed;
        _timer.Enabled = true;
    }

    private void TimerOnElapsed(object? sender, ElapsedEventArgs e)
    {
        AppContainer
            .GetService<IDispatcherHelper>()
            .Invoke(() =>
            {
                CurrentTime = DateTime.Now.ToString("HH:mm");
            });
    }
}
