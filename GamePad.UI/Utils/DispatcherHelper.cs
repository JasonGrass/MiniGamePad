using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GamePad.Interactive.Utils;
using Microsoft.UI.Dispatching;

namespace GamePad.UI.Utils;

internal class DispatcherHelper : IDispatcherHelper
{
    private readonly DispatcherQueue _dispatcherQueue;

    public DispatcherHelper(DispatcherQueue dispatcherQueue)
    {
        _dispatcherQueue =
            dispatcherQueue ?? throw new ArgumentNullException(nameof(dispatcherQueue));
    }

    public void Invoke(Action action)
    {
        // 当前不在 UI 线程，通过保存的调度器执行
        _dispatcherQueue.TryEnqueue(() => action());
    }
}
