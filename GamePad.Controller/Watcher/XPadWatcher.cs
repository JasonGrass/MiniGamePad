using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Serilog;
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
        try
        {
            _guideButtonWatcher.Watch();
        }
        catch (Exception ex)
        {
            Log.Error(ex,"Guide home button watch failed");
        }
    }

    private void OnGamepadButtonPressed(object? sender, Gamepad e)
    {
        if (sender is not XPadWatcherRunner runner)
        {
            return;
        }
        var context = new XPadKeyPressContext(runner.UserIndex, false, e);
        GamepadButtonPressed?.Invoke(this, context);
    }

    private void OnGuideButtonPressed(object? sender, int e)
    {
        var runner = _runners.FirstOrDefault(r => r.UserIndex == (UserIndex)e);
        if (runner == null)
        {
            return;
        }

        var context = new XPadKeyPressContext(runner.UserIndex, true, new Gamepad());

        GamepadButtonPressed?.Invoke(this, context);
    }
}
