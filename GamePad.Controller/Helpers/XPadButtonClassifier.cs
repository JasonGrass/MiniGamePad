using GamePad.Controller.Watcher;
using SharpDX.XInput;

namespace GamePad.Controller.Helpers;

/// <summary>
/// 对按键进行简单分类，这里只考虑一次只按下一个按键的情况。
/// </summary>
public static class XPadButtonClassifier
{
    public static SimplePadButtonType ClassifyButton(XPadKeyPressContext context)
    {
        if (context.IsGuideButtonPressed)
        {
            return SimplePadButtonType.Home;
        }

        var buttonType1 = ClassifyButton(context.Gamepad.Buttons);
        if (buttonType1 != SimplePadButtonType.Other && buttonType1 != SimplePadButtonType.None)
        {
            return buttonType1;
        }

        var buttonType2 = ClassifyThumb(context.Gamepad);
        if (buttonType2 != SimplePadButtonType.Other && buttonType2 != SimplePadButtonType.None)
        {
            return buttonType2;
        }

        if (buttonType1 == SimplePadButtonType.None && buttonType2 == SimplePadButtonType.None)
        {
            return SimplePadButtonType.None;
        }

        return SimplePadButtonType.Other;
    }

    public static SimplePadButtonType ClassifyButton(GamepadButtonFlags buttonFlags)
    {
        return buttonFlags switch
        {
            GamepadButtonFlags.None => SimplePadButtonType.None,
            GamepadButtonFlags.A => SimplePadButtonType.A,
            GamepadButtonFlags.B => SimplePadButtonType.B,
            GamepadButtonFlags.X => SimplePadButtonType.X,
            GamepadButtonFlags.Y => SimplePadButtonType.Y,
            GamepadButtonFlags.DPadUp => SimplePadButtonType.Up,
            GamepadButtonFlags.DPadDown => SimplePadButtonType.Down,
            GamepadButtonFlags.DPadLeft => SimplePadButtonType.Left,
            GamepadButtonFlags.DPadRight => SimplePadButtonType.Right,
            GamepadButtonFlags.Start => SimplePadButtonType.Start,
            GamepadButtonFlags.Back => SimplePadButtonType.Back,
            GamepadButtonFlags.LeftShoulder => SimplePadButtonType.LeftShoulder,
            GamepadButtonFlags.RightShoulder => SimplePadButtonType.RightShoulder,
            _ => SimplePadButtonType.Other,
        };
    }

    private static SimplePadButtonType ClassifyThumb(Gamepad gamepad)
    {
        var xOffset = Pick(gamepad.LeftThumbX, gamepad.RightThumbX);
        var yOffset = Pick(gamepad.LeftThumbY, gamepad.RightThumbY);

        if (gamepad.LeftTrigger > 0)
        {
            return SimplePadButtonType.LeftTrigger;
        }

        if (gamepad.RightTrigger > 0)
        {
            return SimplePadButtonType.RightTrigger;
        }

        if (Math.Abs(xOffset) < 10000 && Math.Abs(yOffset) < 10000)
        {
            // 触发摇杆的阈值，避免误触和判断太过灵敏
            return SimplePadButtonType.None;
        }

        if (xOffset > 0 && xOffset > Math.Abs(yOffset))
        {
            return SimplePadButtonType.Right;
        }

        if (xOffset < 0 && Math.Abs(xOffset) > Math.Abs(yOffset))
        {
            return SimplePadButtonType.Left;
        }

        if (yOffset > 0 && yOffset > Math.Abs(xOffset))
        {
            return SimplePadButtonType.Up;
        }

        if (yOffset < 0 && Math.Abs(yOffset) > Math.Abs(xOffset))
        {
            return SimplePadButtonType.Down;
        }

        return SimplePadButtonType.Other;

        int Pick(int v1, int v2)
        {
            if (v1 == 0 && v2 == 0)
            {
                return 0;
            }
            if (Math.Abs(v1) > Math.Abs(v2))
            {
                return v1;
            }
            return v2;
        }
    }
}
