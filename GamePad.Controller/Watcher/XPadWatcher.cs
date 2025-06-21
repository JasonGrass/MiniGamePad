using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SharpDX.XInput;

namespace GamePad.Controller.Watcher;

internal class XPadWatcher
{
    public static EventHandler<SharpDX.XInput.Gamepad>? GamepadButtonPressed;

    public void Watch()
    {
        XPadWatcherRunner.GamepadButtonPressed += OnGamepadButtonPressed;
    }

    private void OnGamepadButtonPressed(object? sender, Gamepad e)
    {
        GamepadButtonPressed?.Invoke(this, e);
        Debug.WriteLine(e);
    }
}

internal static class XPadWatcherRunner
{
    public static EventHandler<SharpDX.XInput.Gamepad>? GamepadButtonPressed;

    /// <summary>
    /// The main entry point for the application.
    /// </summary>
    public static async Task Watch(TimeSpan interval)
    {
        Debug.WriteLine("Start XGamepadApp");
        // Initialize XInput
        var controllers = new[]
        {
            new SharpDX.XInput.Controller(UserIndex.One),
            new SharpDX.XInput.Controller(UserIndex.Two),
            new SharpDX.XInput.Controller(UserIndex.Three),
            new SharpDX.XInput.Controller(UserIndex.Four),
        };

        // Get 1st controller available
        SharpDX.XInput.Controller? controller = null;
        foreach (var selectController in controllers)
        {
            if (selectController.IsConnected)
            {
                controller = selectController;
                break;
            }
        }

        if (controller == null)
        {
            Debug.WriteLine("No XInput controller installed");
        }
        else
        {
            Debug.WriteLine("Found a XInput controller available");
            Debug.WriteLine(
                "Press buttons on the controller to display events or escape key to exit... "
            );

            // Poll events from joystick
            var previousState = controller.GetState();
            while (controller.IsConnected)
            {
                //if (IsKeyPressed(ConsoleKey.Escape))
                //{
                //    break;
                //}
                var state = controller.GetState();
                if (previousState.PacketNumber != state.PacketNumber)
                {
                    GamepadButtonPressed?.Invoke(null, state.Gamepad);
                }

                await Task.Delay(interval);
                previousState = state;
            }
        }
        Debug.WriteLine("End XGamepadApp");
    }

    /// <summary>
    /// Determines whether the specified key is pressed.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>
    ///   <c>true</c> if the specified key is pressed; otherwise, <c>false</c>.
    /// </returns>
    public static bool IsKeyPressed(ConsoleKey key)
    {
        return Console.KeyAvailable && Console.ReadKey(true).Key == key;
    }
}
