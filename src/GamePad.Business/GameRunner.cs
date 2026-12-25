using System.Diagnostics;
using GamePad.Business.Game;
using GamePad.Business.Models;
using Serilog;

namespace GamePad.Business;

public interface IGameCapture
{
    Task CaptureAsync(Process process, string destination, CancellationToken token);
}

public interface IGameRunner
{
    Task RunAsync(LibraryGame item, GameSimulator simulator, bool resume);
}

public sealed class GameRunner(GameHistory history, IGameCapture capture) : IGameRunner
{
    private Process? _running;

    public bool CloseCurrent()
    {
        var process = _running;
        if (process == null) return true;
        try { return process.HasExited || process.CloseMainWindow(); }
        catch (InvalidOperationException) { return true; }
    }

    public async Task RunAsync(LibraryGame item, GameSimulator simulator, bool resume)
    {
        if (_running != null) throw new InvalidOperationException("已有游戏正在运行。");
        if (!File.Exists(simulator.FilePath)) throw new FileNotFoundException("请在设置中选择 Mesen 程序。");
        // A pre-existing single-instance process can take over the ROM. Never capture or close it.
        foreach (var other in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(simulator.FilePath)))
        {
            using (other)
                if (!other.HasExited) throw new InvalidOperationException("请先关闭已经打开的 Mesen 窗口。");
        }
        var target = history.Resolve(item, simulator);
        if (resume && target.Session == null)
            throw new InvalidOperationException("无法确认该游戏的上次进度，请刷新后重试。");
        var start = Mesen.BuildStart(simulator, target.Rom, resume);
        history.Prepare(item, target);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("无法启动 Mesen。");
        _running = process;
        using var stop = new CancellationTokenSource();
        try
        {
            var shot = history.Cover(item.Game) == null
                ? Task.Run(() => capture.CaptureAsync(process, history.FixedImage(item.Game.Id), stop.Token))
                : Task.CompletedTask;
            await process.WaitForExitAsync();
            stop.Cancel();
            try { await shot; }
            catch (OperationCanceledException) { }
            catch (Exception ex) { Log.Warning(ex, "Cover capture failed"); }
            if (process.ExitCode != 0) throw new InvalidOperationException($"Mesen 退出码为 {process.ExitCode}。");
            history.Played(item.Game.Id);
        }
        finally { _running = null; }
    }
}
