using GamePad.Controller.Helpers;
using SharpDX.XInput;

namespace GamePad.Controller.Watcher;

public class XPadKeyPressContext
{
    public DateTime ActionTime { get; } = DateTime.Now;

    public UserIndex UserIndex { get; }

    public bool IsGuideButtonPressed { get; }

    public SharpDX.XInput.Gamepad Gamepad { get; }

    public SimplePadButtonType SimplePadButtonType { get; }

    public bool IsEmpty()
    {
        if (IsGuideButtonPressed is false && Gamepad.IsEmpty())
        {
            return true;
        }

        return false;
    }

    public XPadKeyPressContext(UserIndex userIndex, bool isGuideButtonPressed, Gamepad gamepad)
    {
        UserIndex = userIndex;
        IsGuideButtonPressed = isGuideButtonPressed;
        Gamepad = gamepad;

        SimplePadButtonType = XPadButtonClassifier.ClassifyButton(this);
    }
}

public static class GamepadExtension
{
    public static bool IsEmpty(this SharpDX.XInput.Gamepad gamepad)
    {
        if (gamepad.Buttons != GamepadButtonFlags.None)
        {
            return false;
        }

        return gamepad
            is {
                LeftThumbX: 0,
                RightThumbX: 0,
                LeftTrigger: 0,
                RightTrigger: 0,
                LeftThumbY: 0,
                RightThumbY: 0
            };
    }
}
