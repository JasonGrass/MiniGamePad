using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SharpDX.XInput;

namespace GamePad.Controller.Watcher;

public class XPadWatcher
{
    public EventHandler<XPadKeyPressContext>? GamepadButtonPressed;

    private readonly List<XPadWatcherRunner> _runners;

    private readonly GuideButtonWatcher _guideButtonWatcher = new GuideButtonWatcher();

    public XPadWatcher()
    {
        _runners = new List<XPadWatcherRunner>();
        for (var i = 0; i < 4; i++)
        {
            var userIndex = (UserIndex)i;
            var runner = new XPadWatcherRunner(userIndex);
            runner.GamepadButtonPressed += OnGamepadButtonPressed;
            _runners.Add(runner);
        }

        _guideButtonWatcher.GuideButtonPressed += OnGuideButtonPressed;
    }

    public void Watch()
    {
        foreach (var runner in _runners)
        {
            _ = runner.Watch();
        }
        _guideButtonWatcher.Watch();
    }

    private void OnGamepadButtonPressed(object? sender, Gamepad e)
    {
        if (sender is not XPadWatcherRunner runner)
        {
            return;
        }
        var context = new XPadKeyPressContext { UserIndex = runner.UserIndex, Gamepad = e };
        GamepadButtonPressed?.Invoke(this, context);
    }

    private void OnGuideButtonPressed(object? sender, int e)
    {
        var runner = _runners.FirstOrDefault(r => r.UserIndex == (UserIndex)e);
        if (runner == null)
        {
            return;
        }

        var context = new XPadKeyPressContext
        {
            UserIndex = runner.UserIndex,
            IsGuideButtonPressed = true,
        };

        GamepadButtonPressed?.Invoke(this, context);
    }
}
