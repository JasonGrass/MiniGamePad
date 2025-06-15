using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using CommunityToolkit.Mvvm.ComponentModel;
using GamePad.Business;
using GamePad.Foundation;
using GamePad.Interactive.Models;
using GamePad.Interactive.Utils;
using Timer = System.Timers.Timer;

namespace GamePad.Interactive.ViewModel;

public partial class MainViewModel : ObservableObject
{
    private readonly Timer _timer;

    [ObservableProperty]
    private string _currentTime = DateTime.Now.ToString("HH:mm");

    [ObservableProperty]
    private ObservableCollection<GameCardViewObject> _recentGameCards = [];

    [ObservableProperty]
    private GameCardViewObject? _selectedGameCard;

    public MainViewModel()
    {
        _timer = new Timer(1000);
        _timer.Elapsed += TimerOnElapsed;
        _timer.Enabled = true;

        _ = Load();
    }

    private async Task Load()
    {
        var items = await new GamePadLoader().Load();
        RecentGameCards = new ObservableCollection<GameCardViewObject>(
            GameCardViewObject.Convert(items)
        );

        SelectedGameCard = RecentGameCards.FirstOrDefault();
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
