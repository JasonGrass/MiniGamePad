using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Windows.System;

namespace GamePad.UI.Utils;

internal class KeyboardSimulator
{
    public static void SimulateKeyPress(VirtualKey key)
    {
        // 使用 SendInput API 模拟键盘按键
        var inputs = new INPUT[2];

        // 按下按键
        inputs[0].type = INPUT_TYPE.INPUT_KEYBOARD;
        inputs[0].union.keyboardInput.wVk = (short)key;
        inputs[0].union.keyboardInput.wScan = 0;
        inputs[0].union.keyboardInput.dwFlags = (uint)KEYEVENTF.KEYDOWN;
        inputs[0].union.keyboardInput.time = 0;
        inputs[0].union.keyboardInput.dwExtraInfo = IntPtr.Zero;

        // 释放按键
        inputs[1].type = INPUT_TYPE.INPUT_KEYBOARD;
        inputs[1].union.keyboardInput.wVk = (short)key;
        inputs[1].union.keyboardInput.wScan = 0;
        inputs[1].union.keyboardInput.dwFlags = (uint)KEYEVENTF.KEYUP;
        inputs[1].union.keyboardInput.time = 0;
        inputs[1].union.keyboardInput.dwExtraInfo = IntPtr.Zero;

        // 发送输入
        SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT)));
    }

    // P/Invoke 定义
    [DllImport("user32.dll")]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public INPUT_TYPE type;
        public InputUnion union;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)]
        public MOUSEINPUT mouseInput;

        [FieldOffset(0)]
        public KEYBDINPUT keyboardInput;

        [FieldOffset(0)]
        public HARDWAREINPUT hardwareInput;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public short wVk;
        public short wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }

    private enum INPUT_TYPE : uint
    {
        INPUT_MOUSE = 0,
        INPUT_KEYBOARD = 1,
        INPUT_HARDWARE = 2,
    }

    [Flags]
    private enum KEYEVENTF : uint
    {
        KEYDOWN = 0x0000,
        EXTENDEDKEY = 0x0001,
        KEYUP = 0x0002,
        UNICODE = 0x0004,
        SCANCODE = 0x0008,
    }

    //// 添加 VirtualKey 枚举，以便我们可以使用它的值
    //public enum VirtualKey : ushort
    //{
    //    Left = 0x25,
    //    Up = 0x26,
    //    Right = 0x27,
    //    Down = 0x28,
    //}
}
