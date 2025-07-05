using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using CommunityToolkit.Mvvm.ComponentModel;
using GamePad.Business;
using GamePad.Business.Config;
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
        var items = AppContainer.GetService<GamePadConfigProvider>().GetGames();
        RecentGameCards = new ObservableCollection<GameCardViewObject>(
            GameCardViewObject.Convert(items)
        );

        SelectedGameCard = RecentGameCards.FirstOrDefault();
    }

    public void StartGame()
    {
        if (SelectedGameCard == null)
        {
            return;
        }

        AppContainer.GetService<GameRunner>().StartGame(SelectedGameCard.Descriptor);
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
