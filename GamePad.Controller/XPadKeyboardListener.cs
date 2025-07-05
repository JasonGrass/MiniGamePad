using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using GamePad.Controller.Watcher;

namespace GamePad.Controller;

public class XPadKeyboardListener
{
    private static readonly TimeSpan KeyPressInterval = TimeSpan.FromMilliseconds(300);

    private readonly XPadWatcher _xPadWatcher;

    private readonly ConcurrentQueue<XPadKeyPressContext> _keyPressQueue = new();

    private bool _isWatching = false;

    /// <summary>
    /// 最后一次按键上下文。
    /// </summary>
    private XPadKeyPressContext? _latestKeyPressContext;

    /// <summary>
    /// 最后一次触发了事件的按键上下文。
    /// </summary>
    private XPadKeyPressContext? _latestRaisePressContext;

    /// <summary>
    /// 手柄按键被按下时触发的事件。
    /// </summary>
    public event EventHandler<XPadKeyPressContext>? XPadKeyPressed;

    public XPadKeyboardListener()
    {
        _xPadWatcher = new XPadWatcher();
        _xPadWatcher.GamepadButtonPressed += OnGamepadButtonPressed;
    }

    public void Run()
    {
        _isWatching = true;
        _xPadWatcher.Watch();
        ProcessKeyPressQueue();
    }

    public void Detach()
    {
        _isWatching = false;
        _latestKeyPressContext = null;
    }

    public void Attach()
    {
        _isWatching = true;
    }

    private void OnGamepadButtonPressed(object? sender, XPadKeyPressContext e)
    {
        if (_latestKeyPressContext != null && _latestKeyPressContext.IsEmpty() && e.IsEmpty())
        {
            return;
        }

        // HOME 键按下，不进行屏蔽
        if (e.IsGuideButtonPressed)
        {
            _latestKeyPressContext = e;
            _keyPressQueue.Enqueue(e);
            return;
        }

        if (_isWatching is false)
        {
            return;
        }

        _latestKeyPressContext = e;
        _keyPressQueue.Enqueue(e);
        // Debug.WriteLine(JsonSerializer.Serialize(e));
        // Debug.WriteLine(e.Gamepad);
    }

    private void ProcessKeyPressQueue()
    {
        Task.Run(async () =>
        {
            while (true)
            {
                if (_keyPressQueue.IsEmpty)
                {
                    await Task.Yield();
                }

                if (_keyPressQueue.TryDequeue(out var keyPressContext))
                {
                    // 处理按键事件
                    var xPadButtonType = keyPressContext.SimplePadButtonType;

                    if (
                        _latestRaisePressContext != null
                        && _latestRaisePressContext.SimplePadButtonType == xPadButtonType
                        && DateTime.Now - _latestRaisePressContext.ActionTime < KeyPressInterval
                    )
                    {
                        // 如果上次按键和这次按键是同一个按键，并且时间间隔小于设定的时间间隔，则忽略这次按键
                        continue;
                    }

                    if (!keyPressContext.IsEmpty())
                    {
                        _latestRaisePressContext = keyPressContext;
                    }

                    RaiseKeyPressEvent(keyPressContext);
                }
            }
        });
    }

    private void RaiseKeyPressEvent(XPadKeyPressContext context)
    {
        Debug.WriteLine($"Processing key press: {context.SimplePadButtonType}");

        try
        {
            XPadKeyPressed?.Invoke(this, context);
        }
        catch (Exception ex)
        {
            // log
        }
    }
}
