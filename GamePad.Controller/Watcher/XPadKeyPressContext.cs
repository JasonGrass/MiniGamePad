using SharpDX.XInput;

namespace GamePad.Controller.Watcher;

public class XPadKeyPressContext
{
    public UserIndex UserIndex { get; set; }

    public bool IsGuideButtonPressed { get; set; }

    public SharpDX.XInput.Gamepad Gamepad { get; set; }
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
