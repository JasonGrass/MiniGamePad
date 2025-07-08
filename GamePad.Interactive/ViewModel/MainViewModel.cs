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
using GamePad.Business.Game;
using GamePad.Foundation;
using GamePad.Interactive.Models;
using GamePad.Interactive.Utils;
using Timer = System.Timers.Timer;

namespace GamePad.Interactive.ViewModel;

public partial class MainViewModel : ObservableObject
{
    private readonly Timer _timer;

    private readonly List<string> _notShowGameIds = ["mesen_exit"];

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
        var items = AppContainer
            .GetService<GameListProvider>()
            .GetGames()
            .Where(g => !_notShowGameIds.Contains(g.Id))
            .ToList();
        RecentGameCards = new ObservableCollection<GameCardViewObject>(
            GameCardViewObject.Convert(items)
        );

        SelectedGameCard = RecentGameCards.FirstOrDefault();
    }

    public async void StartGame()
    {
        if (SelectedGameCard == null)
        {
            return;
        }

        var result = await AppContainer
            .GetService<IMessageBoxHelper>()
            .ShowMessageBox(
                "是否继续上一次的进度？",
                "提示",
                new MessageBoxOption()
                {
                    MessageBoxType = MessageBoxType.YesNoCancel,
                    PrimaryButtonText = "继续上次的进度",
                    SecondaryButtonText = "重新开始游戏",
                    CloseButtonText = "取消",
                }
            );
        if (result == MessageBoxResult.Cancel)
        {
            return;
        }

        AppContainer
            .GetService<GameRunner>()
            .StartGame(SelectedGameCard.Descriptor, result == MessageBoxResult.Ok);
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
