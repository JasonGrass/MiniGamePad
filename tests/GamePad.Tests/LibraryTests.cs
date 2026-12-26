using System.IO.Compression;
using GamePad.Business;
using GamePad.Business.Config;
using GamePad.Business.Game;
using GamePad.Business.Models;
using Xunit;

namespace GamePad.Tests;

public sealed class LibraryTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("gamepad-test-").FullName;
    private string FileAt(string name, string data = "")
    {
        var path = Path.Combine(_root, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, data);
        return path;
    }

    public void Dispose() => Directory.Delete(_root, true);

    [Theory]
    [InlineData(null)]
    [InlineData("Layout = 'LargePreview'")]
    public void FocusRecoveryDefaultsOnAndRemembersOptOut(string? existing)
    {
        if (existing != null) FileAt("gamepad.toml", existing);
        var settings = new GamePadConfigProvider(_root);
        settings.Load();
        Assert.Null(settings.Error);
        var draft = settings.Edit();
        Assert.True(draft.AutoRestoreFocus);
        draft.AutoRestoreFocus = false;
        Assert.True(settings.Current.AutoRestoreFocus);
        settings.Save(draft);
        Assert.False(new GamePadConfigLoader(_root).Load().AutoRestoreFocus);
    }

    [Fact]
    public void SettingsPreserveUnknownKeysOldEntriesAndUserData()
    {
        var path = FileAt("gamepad.toml", """
            GameFolders = ["D:/游戏"]
            Extra = 42
            [[Simulators]]
            SimulatorType = "Mesen"
            FilePath = "D:/Mesen.exe"
            Custom = "legacy"
            [[Games]]
            Id = "mesen_exit"
            """);
        FileAt("game_list.toml", "[[Games]]\nName = \"a\"");
        var loader = new GamePadConfigLoader(_root);
        var cfg = loader.Load();
        Assert.Equal(LibraryLayout.CoverGrid, cfg.Layout);
        cfg.Layout = LibraryLayout.LargePreview;
        Assert.True(cfg.Mesen()!.Fullscreen);
        cfg.Mesen()!.Fullscreen = false;
        cfg.Mesen()!.ExtraArguments = "--abc=test x\n--def";
        cfg.TopLevelOnly.Add(cfg.GameFolders.Single());
        loader.Save(cfg);
        Assert.Equal(2, loader.ReadExistingGames().Count());
        var second = loader.Load();
        Assert.Equal(LibraryLayout.LargePreview, second.Layout);
        Assert.False(second.Mesen()!.Fullscreen);
        Assert.Equal(cfg.Mesen()!.ExtraArguments, second.Mesen()!.ExtraArguments);
        Assert.False(second.Recursive("D:/游戏"));
        Assert.Contains("Extra = 42", File.ReadAllText(path));
        Assert.Contains("legacy", File.ReadAllText(path));
        Assert.True(File.Exists(path + ".bak"));
        File.AppendAllText(path, "\n# changed");
        Assert.Throws<IOException>(() => loader.Save(cfg));
    }

    [Fact]
    public void FirstRunAndEmptySettingsRoundTrip()
    {
        var loader = new GamePadConfigLoader(_root);
        var draft = loader.Load();
        Assert.Empty(draft.GameFolders);
        draft.Simulators.Add(new GameSimulator { SimulatorType = GameSimulatorType.Mesen });
        draft.GameFolders.Add(_root);
        loader.Save(draft);
        draft.GameFolders.Clear();
        loader.Save(draft);
        Assert.Empty(loader.Load().GameFolders);
    }

    [Fact]
    public void SavedSettingsCanBeEditedAndReloaded()
    {
        FileAt("gamepad.toml", """
            GameFolders = ["D:/old", "D:/keep"]
            TopLevelOnly = []
            Simulators = []
            """);
        var settings = new GamePadConfigProvider(_root);
        settings.Load();
        Assert.Null(settings.Error);
        var draft = settings.Edit();
        draft.GameFolders.Add("D:/nesgames");
        draft.GameFolders.Remove("D:/old");
        draft.TopLevelOnly.Add("D:/nesgames");
        draft.Simulators.Add(new GameSimulator { SimulatorType = GameSimulatorType.Mesen });
        Assert.DoesNotContain("D:/nesgames", settings.Current.GameFolders);
        settings.Save(draft);

        var saved = settings.Loader.Load();
        Assert.Equal(["D:/keep", "D:/nesgames"], saved.GameFolders);
        Assert.False(saved.Recursive("D:/nesgames"));
        Assert.True(saved.TopLevelOnly.Remove("D:/nesgames"));
        Assert.True(saved.Simulators.Remove(saved.Mesen()!));
    }

    [Fact]
    public void LegacyGamesAndLabelsRemainEditableAfterLoading()
    {
        var config = Tomlet.TomletMain.To<GameListConfig>("""
            [[Games]]
            Name = "Original"
            Labels = ["NES"]
            """);
        var game = Assert.Single(config.Games);
        game.Labels.Add("Action");
        Assert.Equal(["NES", "Action"], game.Labels);
        config.Games.Add(new GameDescriptor { Name = "New" });
        Assert.Equal(["Original", "New"], config.Games.Select(g => g.Name));
    }

    [Fact]
    public void IndexHandlesOverlappingFoldersContentAndRemoval()
    {
        var a = FileAt("A/test.nes", "A");
        FileAt("A/sub/renamed.NES", "A");
        FileAt("A/sub/test.nes", "B");
        FileAt("A/other.txt", "C");
        string root = Path.GetDirectoryName(Path.GetFullPath(a))!;
        var cfg = new GamePadConfig { GameFolders = [root, Path.Combine(root, "sub")] };
        var loader = new GameListLoader(_root);
        var scan = loader.Scan(cfg, [new() { FilePath = a, MainImagePath = "pic.png" }]);
        Assert.Equal(3, scan.Hashed);
        Assert.Equal(2, scan.Games.Count);
        Assert.Equal(Path.Combine(root,"pic.png"), scan.Games.Single(g => g.Sources.Length == 2).Game.MainImagePath);
        Assert.Equal(0, loader.Scan(cfg, []).Hashed);
        cfg.GameFolders.RemoveAt(1);
        cfg.TopLevelOnly.Add(root);
        Assert.Single(loader.Cached(cfg, []));
        Assert.Single(loader.Scan(cfg, []).Games);
        File.WriteAllText(a, "longer");
        Assert.Equal(1, loader.Scan(cfg, []).Hashed);
        cfg.GameFolders.Clear();
        Assert.Empty(loader.Scan(cfg, []).Games);
        Assert.True(File.Exists(a));
    }

    [Fact]
    public void HiddenExitAndBrokenIndex()
    {
        FileAt("cache/index.json", "{bad");
        var path = FileAt("exit.nes");
        var scan = new GameListLoader(_root).Scan(new() { GameFolders = [_root, "missing"] },
            [new() { Id = "mesen_exit", FilePath = path }]);
        Assert.Empty(scan.Games);
        Assert.Equal(1, scan.Unavailable);
    }

    [Fact]
    public void SameNameVersionsKeepSeparateSessions()
    {
        FileAt("A/foo.nes", "A");
        FileAt("B/foo.nes", "B");
        var games = new GameListLoader(_root).Scan(new() { GameFolders = [_root] }, []).Games;
        var sim = new GameSimulator { StateCacheFolder = _root };
        var history = new GameHistory(_root);
        var first = history.Resolve(games[0], sim);
        history.Prepare(games[0], first);
        var second = history.Resolve(games[1], sim);
        Assert.True(second.Isolated);
        Assert.NotEqual(first.Archive, second.Archive);
        history.Prepare(games[1], second);
        Assert.Equal(File.ReadAllText(games[1].Game.FilePath), File.ReadAllText(second.Rom));
        Assert.Equal(second, new GameHistory(_root).Resolve(games[1], sim));
    }

    [Fact]
    public void SessionImageMustBelongToSelectedGame()
    {
        var path = FileAt("A/foo.nes", "a");
        var other = FileAt("B/foo.nes", "b");
        var archive = Path.Combine(_root, "foo.rgd");
        using (var zip = ZipFile.Open(archive, ZipArchiveMode.Create))
        {
            using (var text = new StreamWriter(zip.CreateEntry("RomInfo.txt").Open()))
                text.Write("foo\n" + path + "\n\n");
            zip.CreateEntry("Savestate.mss");
            using var image = zip.CreateEntry("Screenshot.png").Open();
            image.Write([137,80,78,71,13,10,26,10,0]);
        }
        var preview = Path.Combine(_root, "preview.png");
        Assert.Null(RecentSession.Read(archive, preview, other));
        Assert.False(File.Exists(preview));
        Assert.Equal(preview, RecentSession.Read(archive, preview, path)!.Preview);
        Assert.True(File.Exists(preview));
        File.WriteAllText(archive, "broken");
        Assert.Null(RecentSession.Read(archive));
    }

    [Fact]
    public void PatchAndRomTogetherDetermineIdentity()
    {
        var file = FileAt("A.nes", "rom");
        var patch = FileAt("A.ips", "patch");
        Assert.Equal(patch, GameListLoader.FindPatch(file));
        Assert.NotEqual(GameListLoader.Fingerprint(file, null), GameListLoader.Fingerprint(file, patch));
    }

    [Fact]
    public void ExistingGameGetsFixedCoverAndSeparateLatestPreview()
    {
        var file = Path.GetFullPath(FileAt("A/test.nes", "rom"));
        var folder = Path.GetDirectoryName(file)!;
        var config = new GamePadConfig { GameFolders = [folder] };
        var game = Assert.Single(new GameListLoader(_root).Scan(config, []).Games);
        var simulator = new GameSimulator { StateCacheFolder = _root };
        var history = new GameHistory(_root);
        var archive = Path.Combine(_root, "test.rgd");
        void SaveSession(byte marker)
        {
            using var output = File.Create(archive);
            using var zip = new ZipArchive(output, ZipArchiveMode.Create);
            using (var text = new StreamWriter(zip.CreateEntry("RomInfo.txt").Open()))
                text.WriteLine($"test\n{file}\n");
            zip.CreateEntry("Savestate.mss");
            using var image = zip.CreateEntry("Screenshot.png").Open();
            image.Write([137,80,78,71,13,10,26,10,marker]);
        }
        SaveSession(1);
        history.ImportExistingCovers([game], simulator, default);
        SaveSession(2);
        history.ImportExistingCovers([game], simulator, default);
        var target = history.Resolve(game, simulator, true);
        Assert.Equal(1, File.ReadAllBytes(history.Cover(game.Game)!)[^1]);
        Assert.True(history.NeedsCoverCapture(game.Game, false, 1));
        Assert.Equal(2, File.ReadAllBytes(target.Session!.Preview!)[^1]);
        history.ClearCover(game.Game);
        history = new GameHistory(_root);
        history.ImportExistingCovers([game], simulator, default);
        Assert.Null(history.Cover(game.Game));
        Assert.Equal(2, File.ReadAllBytes(history.Resolve(game, simulator, true).Session!.Preview!)[^1]);
        var cover = FileAt("manual.png");
        history.SetCover(game.Game.Id, cover);
        Assert.Equal(cover, new GameHistory(_root).Cover(game.Game));
    }

    [Fact]
    public void FavoritesRoundTripWithoutChangingPlayHistory()
    {
        FileAt("history.json", """{"id":{"LastPlayed":"2026-01-01T00:00:00Z"}}""");
        var history = new GameHistory(_root);
        var played = history.LastPlayed("id");
        Assert.NotNull(played);
        Assert.Null(history.FavoritedAt("id"));
        history.SetFavorite("id", true);
        var saved = new GameHistory(_root);
        Assert.NotNull(saved.FavoritedAt("id"));
        Assert.Equal(history.FavoritedAt("id"), saved.FavoritedAt("id"));
        saved.SetFavorite("id", false);
        var reopened = new GameHistory(_root);
        Assert.Null(reopened.FavoritedAt("id"));
        Assert.Equal(played, reopened.LastPlayed("id"));
    }

    [Fact]
    public void InvalidHistoryIsNotOverwritten()
    {
        var path = FileAt("history.json", "{");
        var history = new GameHistory(_root);
        Assert.NotNull(history.Error);
        Assert.Throws<IOException>(() => history.SetFavorite("id", true));
        Assert.Null(history.FavoritedAt("id"));
        Assert.Throws<IOException>(() => history.Played("id"));
        Assert.Equal("{", File.ReadAllText(path));
    }

    [Fact]
    public void PortablePatchIsRehashedOnlyWhenChanged()
    {
        var dir = Directory.CreateDirectory(Path.Combine(_root, "rom")).FullName;
        var exe = FileAt("Mesen.exe");
        FileAt("settings.json", """{"Preferences":{"AutoLoadPatches":true}}""");
        FileAt("rom/test.nes", "test");
        var patch = FileAt("rom/test.ips","v1");
        var loader = new GameListLoader(_root);
        var cfg = new GamePadConfig { GameFolders = [dir], Simulators =
            [new() { SimulatorType = GameSimulatorType.Mesen, FilePath = exe }] };
        Assert.Equal(1, loader.Scan(cfg, []).Hashed);
        Assert.Equal(0, loader.Scan(cfg, []).Hashed);
        File.AppendAllText(patch, "v2");
        Assert.Equal(1, loader.Scan(cfg, []).Hashed);
    }

    [Fact]
    public void DiscoversPortableMesenAndPreservesSpaces()
    {
        var exe = FileAt("Mesen 2/Mesen.exe");
        FileAt("Mesen 2/settings.json", "{}");
        Assert.Contains(Path.GetFullPath(exe), Mesen.Discover("", [_root]));
        var sim = new GameSimulator { FilePath = exe, ExtraArguments = "--doNotSaveSettings\n--custom=中 文" };
        Assert.Equal(Path.Combine(_root, "Mesen 2", "RecentGames"), Mesen.RecentFolder(sim));
        var start = Mesen.BuildStart(sim, "D:/游戏/测试 1.nes", true);
        Assert.Equal("D:/游戏/测试 1.nes", start.ArgumentList[0]);
        Assert.Contains("--custom=中 文", start.ArgumentList);
        Assert.Contains("--loadLastSession", start.ArgumentList);
        Assert.False(start.UseShellExecute);
        sim.ExtraArguments = "--LOADLASTSESSION";
        Assert.Throws<ArgumentException>(() => Mesen.BuildStart(sim, "a", false));
    }
}
