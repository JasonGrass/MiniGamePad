using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace GamePad.UI.Utils;

internal sealed class VirtualDesktop
{
    [ComImport, Guid("AA509086-5CA9-4C25-8F95-589D3C07B48A")]
    private class VirtualDesktopManager { }

    [ComImport, Guid("A5CD92FF-29BE-454C-8D04-D82879FB3F1B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IVirtualDesktopManager
    {
        [PreserveSig]
        int IsWindowOnCurrentVirtualDesktop(nint window, out int current);
    }

    private IVirtualDesktopManager? _manager;

    public bool IsCurrent(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == 0) return false;
        try
        {
            _manager ??= (IVirtualDesktopManager)new VirtualDesktopManager();
            if (_manager.IsWindowOnCurrentVirtualDesktop(handle, out var current) == 0)
                return current != 0;
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or UnauthorizedAccessException)
        {
            // Explorer may be restarting. Skip activation and reconnect on the next check.
        }
        _manager = null;
        return false;
    }
}
