using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Timers;

namespace GamePad.Controller.Watcher;

/// <summary>
/// 监控 Xbox 控制器的 Guide 按钮（Xbox 按钮）按下事件。
/// </summary>
internal class GuideButtonWatcher
{
    private const ushort XINPUT_GAMEPAD_GUIDE = 0x0400;

    [DllImport("xinput1_3.dll", EntryPoint = "#100")] // 使用 XInputGetStateEx 的 ordinal
    private static extern int XInputGetStateEx(int dwUserIndex, ref XInputStateEx pState);

    [StructLayout(LayoutKind.Sequential)]
    private struct XInputStateEx
    {
        public uint dwPacketNumber;
        public XInputGamepad Gamepad;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XInputGamepad
    {
        public ushort wButtons;
        public byte bLeftTrigger;
        public byte bRightTrigger;
        public short sThumbLX;
        public short sThumbLY;
        public short sThumbRX;
        public short sThumbRY;
    }

    private System.Timers.Timer? _timer;

    public void Watch()
    {
        _timer = new System.Timers.Timer(10);
        _timer.Elapsed += CheckController;
        _timer.AutoReset = true;
        _timer.Enabled = true;
    }

    private void CheckController(object? sender, ElapsedEventArgs e)
    {
        for (int i = 0; i < 4; i++) // 检查所有四个玩家索引
        {
            var state = new XInputStateEx();
            if (XInputGetStateEx(i, ref state) == 0) // 成功获取状态
            {
                if ((state.Gamepad.wButtons & XINPUT_GAMEPAD_GUIDE) != 0)
                {
                    HandleGuideButtonPressed(i);
                }
            }
        }
    }

    private void HandleGuideButtonPressed(int userIndex)
    {
        // 在此处处理 Guide 键按下事件
        // Debug.WriteLine("Guide 按钮被按下！");
        GuideButtonPressed?.Invoke(this, userIndex);
    }

    public event EventHandler<int>? GuideButtonPressed;
}
