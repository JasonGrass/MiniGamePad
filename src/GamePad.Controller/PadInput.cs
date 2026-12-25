using Button = GamePad.Controller.SimplePadButtonType;

namespace GamePad.Controller;

// One independent state machine per XInput slot. Only directions auto-repeat.
public sealed class PadInput
{
    private ushort _previous;
    private bool _triggerDown;
    private Button _direction;
    private long _repeatAt;

    public Button Read(ushort buttons, int x, int y, long now, byte rightTrigger = 0)
    {
        int pressed = buttons & ~_previous;
        _previous = buttons;
        // Separate press and release thresholds prevent repeated input near the trigger point.
        bool triggerPressed = !_triggerDown && rightTrigger >= 96;
        _triggerDown = triggerPressed || (_triggerDown && rightTrigger > 40);
        if ((pressed & 0x400) != 0) return Button.Home;
        if ((pressed & 0x2000) != 0) return Button.B;
        if ((pressed & 0x1000) != 0) return Button.A;
        if ((pressed & 0x4000) != 0) return Button.X;
        if ((pressed & 0x8000) != 0) return Button.Y;
        if ((pressed & 0x10) != 0) return Button.Start;
        if ((pressed & 0x200) != 0) return Button.RB;
        if (triggerPressed) return Button.RT;
        var direction = (buttons & 15) switch
        {
            int d when (d & 1) != 0 => Button.Up,
            int d when (d & 2) != 0 => Button.Down,
            int d when (d & 4) != 0 => Button.Left,
            int d when (d & 8) != 0 => Button.Right,
            _ when Math.Max(Math.Abs(x), Math.Abs(y)) < 14000 => Button.None,
            _ when Math.Abs(x) > Math.Abs(y) => x > 0 ? Button.Right : Button.Left,
            _ => y > 0 ? Button.Up : Button.Down
        };
        if (direction == _direction && (direction == Button.None || now < _repeatAt))
            return Button.None;
        _repeatAt = now + (direction == _direction ? 135 : 395);
        return _direction = direction;
    }
}
