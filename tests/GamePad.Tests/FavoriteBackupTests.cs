using GamePad.Business.Config;
using GamePad.Business.Game;
using GamePad.Business.Models;
using Xunit;

namespace GamePad.Tests;

public sealed class FavoriteBackupTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("gamepad-favorites-").FullName;
    private readonly GamePadConfigProvider _settings;
    private readonly GameHistory _history;
    private readonly FavoriteBackups _backups;
    private static readonly string A = new('A', 64);
    private static readonly string B = new('B', 64);
    private static readonly string C = new('C', 64);

    public FavoriteBackupTests()
    {
        _settings = new(_root);
        _history = new(_root);
        _backups = new(_settings, _history);
    }

    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public void MergeKeepsCurrentTimesAndReplaceOnlyUpdatesFavorites()
    {
        _history.SetFavorite(A, true);
        _history.SetFavorite(B, true);
        var a = _history.FavoritedAt(A);
        var b = _history.FavoritedAt(B);
        var backup = _backups.Create("春节前");
        _history.SetFavorite(A, false);
        _history.SetFavorite(B, true);
        _history.SetFavorite(C, true);
        _history.Played(C);
        var played = _history.LastPlayed(C);
        var cover = Path.Combine(_root, "manual.png");
        File.WriteAllText(cover, "image");
        _history.SetCover(C, cover);
        var newer = _history.FavoritedAt(B);

        var merge = _backups.PrepareRestore(backup.Id, merge: true);
        Assert.Equal((1, 0), (merge.Added, merge.Removed));
        Assert.Null(_history.FavoritedAt(A));
        merge.Apply();
        Assert.Equal(a, _history.FavoritedAt(A));
        Assert.Equal(newer, _history.FavoritedAt(B));
        Assert.NotNull(_history.FavoritedAt(C));
        Assert.Equal(0, _backups.PrepareRestore(backup.Id, merge: true).Added);

        _history.SetFavorite(A, false);
        var replace = _backups.PrepareRestore(backup.Id, merge: false);
        Assert.Equal((1, 1), (replace.Added, replace.Removed));
        replace.Apply();
        var reopened = new GameHistory(_root);
        Assert.Equal(a, reopened.FavoritedAt(A));
        Assert.Equal(b, reopened.FavoritedAt(B));
        Assert.Null(reopened.FavoritedAt(C));
        Assert.Equal(played, reopened.LastPlayed(C));
        Assert.Equal(cover, reopened.UserCover(new GameDescriptor { Id = C }));
    }

    [Fact]
    public void LockAppliesOnSaveAndGuardsPendingRestoreAndDelete()
    {
        File.WriteAllText(Path.Combine(_root, "gamepad.toml"), "Layout = 'LargePreview'");
        _settings.Load();
        var draft = _settings.Edit();
        Assert.False(draft.LibraryLocked);
        draft.LibraryLocked = true;
        var first = _backups.Create("春节 / 1:2");
        var pending = _backups.PrepareRestore(first.Id, false);
        _settings.Save(draft);
        Assert.True(new GamePadConfigLoader(_root).Load().LibraryLocked);
        var second = _backups.Create(first.Name);
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(2, _backups.List().Count);
        Assert.Throws<InvalidOperationException>(pending.Apply);
        Assert.Throws<InvalidOperationException>(() => _backups.PrepareRestore(first.Id, true));
        Assert.Throws<InvalidOperationException>(() => _backups.Delete(second.Id));
        var unlock = _settings.Edit();
        unlock.LibraryLocked = false;
        Assert.Throws<InvalidOperationException>(() => _backups.Delete(first.Id));
        _settings.Save(unlock);
        _backups.Delete(first.Id);
        Assert.Equal(second, Assert.Single(_backups.List()));
    }

    [Fact]
    public void InvalidBackupDoesNotBlockOtherBackupsOrChangeHistory()
    {
        var empty = _backups.Create("");
        Assert.NotEmpty(empty.Name);
        _history.SetFavorite(A, true);
        var bad = _backups.Create("broken");
        var file = Path.Combine(_root, "backups", "favorites", $"{bad.Id:N}.json");
        var json = File.ReadAllText(file);
        foreach (var broken in new[] { "{", "{}", json.Replace("\"Version\":1", "\"Version\":2"),
            json.Replace("\"Count\":1", "\"Count\":2"), json.Replace(A, "") })
        {
            File.WriteAllText(file, broken);
            Assert.False(_backups.List().Single(b => b.Id == bad.Id).IsValid);
            Assert.Throws<InvalidDataException>(() => _backups.PrepareRestore(bad.Id, false));
            Assert.NotNull(_history.FavoritedAt(A));
        }
        _backups.Delete(bad.Id);
        Assert.Equal(empty, Assert.Single(_backups.List()));
        _backups.PrepareRestore(empty.Id, false).Apply();
        Assert.Null(_history.FavoritedAt(A));
    }

    [Fact]
    public void RestoresUnscannedFavoriteToFreshHistoryWithoutCopyingPlayData()
    {
        _history.Played(A);
        _history.SetFavorite(A, true);
        var backup = _backups.Create("test");
        var fresh = new GameHistory(Path.Combine(_root, "fresh"));
        var service = new FavoriteBackups(_settings, fresh);
        service.PrepareRestore(backup.Id, true).Apply();
        Assert.Equal(_history.FavoritedAt(A), fresh.FavoritedAt(A));
        Assert.Null(fresh.LastPlayed(A));
    }

    [Fact]
    public void FailedCommitLeavesMemoryAndDiskIntact()
    {
        var empty = _backups.Create("");
        _history.SetFavorite(A, true);
        var replace = _backups.PrepareRestore(empty.Id, false);
        using (File.OpenRead(Path.Combine(_root, "history.json")))
            Assert.True(Record.Exception(replace.Apply) is IOException or UnauthorizedAccessException);
        Assert.NotNull(_history.FavoritedAt(A));
        Assert.NotNull(new GameHistory(_root).FavoritedAt(A));
    }
}
