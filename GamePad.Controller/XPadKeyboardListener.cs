using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using GamePad.Controller.Watcher;
using SharpDX.XInput;

namespace GamePad.Controller;

public class XPadKeyboardListener
{
    private readonly XPadWatcher _xPadWatcher;

    public XPadKeyboardListener()
    {
        _xPadWatcher = new XPadWatcher();
        _xPadWatcher.GamepadButtonPressed += OnGamepadButtonPressed;
    }

    public void Run()
    {
        _xPadWatcher.Watch();
    }

    private void OnGamepadButtonPressed(object? sender, XPadKeyPressContext e)
    {
        if (e.IsGuideButtonPressed is false && e.Gamepad.IsEmpty())
        {
            return;
        }

        Debug.WriteLine(JsonSerializer.Serialize(e));
        Debug.WriteLine(e.Gamepad);
    }
}
