using System.Runtime.InteropServices;
using Serilog;

namespace GamePad.Controller.Watcher;

public sealed class XPadWatcher : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    private struct State
    {
        public uint Packet;
        public ushort Buttons;
        public byte LT, RT;
        public short LX, LY, RX, RY;
    }

    [DllImport("xinput1_4.dll", EntryPoint = "#100")]
    private static extern uint Extended(int slot, out State state);

    [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
    private static extern uint Standard(int slot, out State state);

    private bool _extended = true;
    private readonly CancellationTokenSource _stop = new();
    private Task? _worker;
    public event Action<int, SimplePadButtonType>? Pressed;
    public event Action<string>? StatusChanged;
    public string Status { get; private set; } = "正在检测手柄…";

    public void Start() => _worker ??= Task.Run(PollAsync);

    private uint Read(int index, out State state)
    {
        if (_extended)
        {
            try { return Extended(index, out state); }
            catch (EntryPointNotFoundException)
            {
                _extended = false;
                Log.Warning("XInput extended state unavailable. Using standard API without Guide");
            }
        }
        return Standard(index, out state);
    }

    private async Task PollAsync()
    {
        var token = _stop.Token;
        var inputs = new PadInput[4];
        var results = new uint?[4];
        var probeAt = new long[4];
        Log.Information("XInput 1.4 scanning slots 1–4");
        try
        {
            while (!token.IsCancellationRequested)
            {
                bool changed = false;
                long now = Environment.TickCount64;
                for (int i = 0; i < inputs.Length; i++)
                {
                    if (now < probeAt[i]) continue;
                    uint result = Read(i, out var state);
                    if (results[i] != result)
                    {
                        results[i] = result;
                        inputs[i] = new();
                        changed = true;
                        Log.Information("XInput slot {Slot} {Connection} code={Result}", i + 1,
                            result == 0 ? "connected" : result == 1167 ? "disconnected" : "error", result);
                    }
                    if (result != 0) { probeAt[i] = now + 1000; continue; }

                    bool rightStick = Math.Max(Math.Abs((int)state.RX), Math.Abs((int)state.RY))
                        > Math.Max(Math.Abs((int)state.LX), Math.Abs((int)state.LY));
                    var key = inputs[i].Read(state.Buttons, rightStick ? state.RX : state.LX,
                        rightStick ? state.RY : state.LY, now, state.RT);
                    if (key != SimplePadButtonType.None) Pressed?.Invoke(i + 1, key);
                }
                if (changed)
                {
                    var connected = Enumerable.Range(0, 4).Where(i => results[i] == 0).Select(i => i + 1).ToArray();
                    Status = connected.Length == 0 ? "未检测到 XInput 手柄" : "手柄已连接  ·  " + string.Join(" / ", connected);
                    if (results.Any(r => r is not (0 or 1167))) Status += "  ·  检测异常，请查看日志";
                    StatusChanged?.Invoke(Status);
                }
                await Task.Delay(results.Contains(0u) ? 16 : 500, token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            Log.Error(ex, "XInput polling stopped");
            StatusChanged?.Invoke(Status = "手柄检测失败，请查看日志");
        }
    }

    public void Dispose()
    {
        _stop.Cancel();
        _worker?.GetAwaiter().GetResult();
        _stop.Dispose();
    }
}

