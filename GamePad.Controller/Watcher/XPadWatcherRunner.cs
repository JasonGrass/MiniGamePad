using SharpDX.XInput;

namespace GamePad.Controller.Watcher;

internal class XPadWatcherRunner
{
    private static readonly TimeSpan DefaultInterval = TimeSpan.FromMilliseconds(100);

    private readonly SharpDX.XInput.Controller _controller;

    public UserIndex UserIndex { get; }

    public bool IsDispose { get; set; }

    public EventHandler<SharpDX.XInput.Gamepad>? GamepadButtonPressed;

    public XPadWatcherRunner(UserIndex userIndex)
    {
        UserIndex = userIndex;
        _controller = new SharpDX.XInput.Controller(userIndex);
    }

    public async Task Watch()
    {
        var previousState = _controller.GetState();

        while (!IsDispose)
        {
            try
            {
                if (!_controller.IsConnected)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2));
                    continue;
                }

                //if (IsKeyPressed(ConsoleKey.Escape))
                //{
                //    break;
                //}
                var state = _controller.GetState();
                if (previousState.PacketNumber != state.PacketNumber)
                {
                    GamepadButtonPressed?.Invoke(this, state.Gamepad);
                }

                await Task.Delay(DefaultInterval);
                previousState = state;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                throw;
            }
        }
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