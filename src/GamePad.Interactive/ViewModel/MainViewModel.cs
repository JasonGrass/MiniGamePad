using CommunityToolkit.Mvvm.ComponentModel;
using GamePad.Business;
using GamePad.Business.Config;
using GamePad.Business.Game;
using GamePad.Interactive.Models;

namespace GamePad.Interactive.ViewModel;

public partial class MainViewModel(GameListProvider library, GamePadConfigProvider settings,
    GameHistory history, IGameRunner runner) : ObservableObject
{
    private List<GameCardViewObject> _all = [];
    private readonly Dictionary<string, (bool Favorite, DateTime? Time)> _sortKeys = new();
    private int _selection;
    private CancellationTokenSource? _scan;
    private string _query = "";

    [ObservableProperty] private List<GameCardViewObject> _cards = [];
    [ObservableProperty] private GameCardViewObject? _selected;
    [ObservableProperty] private string? _preview;
    [ObservableProperty] private string _playText = "开始游戏";
    [ObservableProperty] private string _lastPlayed = "";
    [ObservableProperty] private bool _busy;
    [ObservableProperty] private string _status = "正在读取游戏库…";
    [ObservableProperty] private string _error = "";
    [ObservableProperty] private bool _running;

    public FavoriteBackups Backups { get; } = new(settings, history);
    public bool CanEditLibrary => !settings.Current.LibraryLocked && settings.Error == null;

    public void RestoreFavorites(FavoriteRestore restore)
    {
        restore.Apply();
        foreach (var card in _all)
            card.IsFavorite = history.FavoritedAt(card.Id).HasValue;
    }

    public async Task RefreshAsync(bool first = false, bool force = false)
    {
        _scan?.Cancel();
        using var cts = _scan = new();
        Busy = true;
        Error = "";
        try
        {
            if (settings.Error != null) throw new InvalidOperationException(settings.Error);
            if (first)
            {
                _sortKeys.Clear();
                var cached = await library.Cached();
                if (cts.IsCancellationRequested) return;
                if (cached.Count > 0) await SetGamesAsync(cached, cts.Token);
            }
            Status = "正在扫描游戏目录…";
            var result = await library.Scan(cts.Token, force);
            if (cts.IsCancellationRequested) return;
            await SetGamesAsync(result.Games, cts.Token);
            Status = $"{_all.Count} 款游戏  ·  {settings.Current.GameFolders.Count} 个目录";
            if (result.Unavailable > 0) Error = $"{result.Unavailable} 个目录或文件不可用，请检查设置。";
            if (history.Error != null) Error = history.Error;
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            Status = "读取游戏库失败";
            Error = ex.Message;
        }
        finally
        {
            if (_scan == cts) { Busy = false; _scan = null; }
        }
    }

    private async Task SetGamesAsync(List<LibraryGame> entries, CancellationToken token)
    {
        var cards = await Task.Run(() => entries.Select(item =>
            new GameCardViewObject(item, history.Cover(item.Game))).ToList(), token);
        token.ThrowIfCancellationRequested();
        _all = cards;
        OrderLibrary();
    }

    private void OrderLibrary()
    {
        // A rescan can replace the cards. Keep this visit's order but show the live stars.
        foreach (var card in _all)
        {
            var favorite = history.FavoritedAt(card.Id);
            card.IsFavorite = favorite.HasValue;
            _sortKeys.TryAdd(card.Id, (card.IsFavorite, favorite ?? history.LastPlayed(card.Id)));
        }
        _all = _all.OrderByDescending(card => _sortKeys[card.Id])
            .ThenBy(card => card.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        Filter(_query);
    }

    public void ToggleFavorite(GameCardViewObject card)
    {
        if (Running || !CanEditLibrary) return;
        try
        {
            history.SetFavorite(card.Id, !card.IsFavorite);
            card.IsFavorite = !card.IsFavorite;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Error = "保存收藏状态失败。" + ex.Message;
        }
    }

    public void Filter(string query)
    {
        _query = query.Trim();
        var previous = Selected?.Id;
        Cards = _all.Where(g => g.Name.Contains(_query, StringComparison.OrdinalIgnoreCase)
            || g.Caption.Contains(_query, StringComparison.OrdinalIgnoreCase)).ToList();
        Selected = Cards.FirstOrDefault(g => g.Id == previous) ?? Cards.FirstOrDefault();
    }

    partial void OnSelectedChanged(GameCardViewObject? oldValue, GameCardViewObject? newValue)
    {
        if (oldValue != null) oldValue.IsSelected = false;
        if (newValue != null) newValue.IsSelected = true;
        _ = UpdatePreviewAsync();
    }

    public async Task UpdatePreviewAsync()
    {
        int version = ++_selection;
        var card = Selected;
        Preview = card?.CoverPath;
        PlayText = "开始游戏";
        LastPlayed = "";
        if (card == null) return;
        try
        {
            var sim = settings.Current.Mesen();
            await Task.Delay(120);
            if (version != _selection) return;
            var target = sim == null ? null : await Task.Run(() => history.Resolve(card.Entry, sim, true));
            if (version != _selection) return;
            var last = target?.Session?.Saved ?? history.LastPlayed(card.Id);
            LastPlayed = last.HasValue ? $"上次游玩   {last.Value.ToLocalTime():yyyy-MM-dd HH:mm}" : "尚未游玩";
            if (target?.Session != null)
            {
                PlayText = "继续游戏";
                Preview = target.Session.Preview ?? card.CoverPath;
            }
        }
        catch (Exception ex) { if (version == _selection) Error = ex.Message; }
    }

    public void SetCover(GameCardViewObject card, string path)
    {
        if (Running || !CanEditLibrary) return;
        history.SetCover(card.Id, path);
        card.CoverPath = path;
        if (Selected == card) _ = UpdatePreviewAsync();
    }

    public bool HasUserCover(GameCardViewObject card) => history.UserCover(card.Entry.Game) != null;

    public void ClearCover(GameCardViewObject card)
    {
        if (Running || !CanEditLibrary || card.CoverPath == null) return;
        history.ClearCover(card.Entry.Game);
        card.CoverPath = null;
        if (Selected == card) _ = UpdatePreviewAsync();
    }

    public bool CanResume(GameCardViewObject card) => settings.Current.Mesen() is { } sim &&
        history.Resolve(card.Entry, sim).Session != null;

    public async Task StartAsync(GameCardViewObject card, bool resume)
    {
        if (Running) return;
        Running = true;
        Error = "";
        try
        {
            var simulator = settings.Current.Mesen() ?? throw new InvalidOperationException("请先在设置中选择 Mesen。");
            await runner.RunAsync(card.Entry, simulator, resume);
            _sortKeys.Clear();
            OrderLibrary();
        }
        finally
        {
            Running = false;
            Selected = Cards.FirstOrDefault(c => c.Id == card.Id) ?? Selected;
            if (Selected != null)
            {
                // A new automatic cover can replace the image at exactly the same path.
                Selected.CoverPath = null;
                Preview = null;
                Selected.CoverPath = history.Cover(Selected.Entry.Game);
            }
            await UpdatePreviewAsync();
        }
    }
}

