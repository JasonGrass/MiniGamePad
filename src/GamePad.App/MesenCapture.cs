using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using GamePad.Business;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using WinRT;

namespace GamePad.App;

// Only request frames from the HWND of the process we started. Never fall back to desktop capture.
internal sealed class MesenCapture : IGameCapture
{
    public async Task CaptureAsync(Process process, string destination, CancellationToken token)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 18362)
            || !GraphicsCaptureSession.IsSupported()) return;

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(12));
        token = deadline.Token;
        nint window;
        do
        {
            await Task.Delay(100, token);
            process.Refresh();
            if (process.HasExited) return;
            window = process.MainWindowHandle;
        } while (window == 0 || !process.MainWindowTitle.Contains("Mesen", StringComparison.OrdinalIgnoreCase));

        var factory = GraphicsCaptureItem.As<IGraphicsCaptureItemInterop>();
        var iid = new Guid("79c3f95b-31f7-4ec2-a464-632ef5d30760");
        var pointer = factory.CreateForWindow(window, ref iid);
        GraphicsCaptureItem item;
        try { item = GraphicsCaptureItem.FromAbi(pointer); }
        finally { Marshal.Release(pointer); }
        using var device = CreateDevice();
        const DirectXPixelFormat format = DirectXPixelFormat.B8G8R8A8UIntNormalized;
        var size = item.Size;
        using var pool = Direct3D11CaptureFramePool.CreateFreeThreaded(device, format, 2, size);
        using var session = pool.CreateCaptureSession(item);
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041)) session.IsCursorCaptureEnabled = false;
        session.StartCapture();
        // A fullscreen transition can paint into the initial, much smaller surface.
        // Wait for it to settle and discard frames queued before the resize.
        long stableSince = Environment.TickCount64;
        while (!process.HasExited)
        {
            await Task.Delay(100, token);
            using var frame = pool.TryGetNextFrame();
            if (frame == null || frame.ContentSize.Width < 160 || frame.ContentSize.Height < 120) continue;
            if (frame.ContentSize.Width != size.Width || frame.ContentSize.Height != size.Height)
            {
                stableSince = Environment.TickCount64;
                size = frame.ContentSize;
                frame.Dispose();
                pool.Recreate(device, format, 2, size);
                continue;
            }
            if (Environment.TickCount64 - stableSince < 350) continue;
            using var bitmap = await SoftwareBitmap.CreateCopyFromSurfaceAsync(frame.Surface);
            if (!HasPicture(bitmap)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            using var stream = new InMemoryRandomAccessStream();
            var png = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
            png.SetSoftwareBitmap(bitmap);
            if (bitmap.PixelWidth > 640)
            {
                png.BitmapTransform.ScaledWidth = 640;
                png.BitmapTransform.ScaledHeight = (uint)(640 * bitmap.PixelHeight / bitmap.PixelWidth);
            }
            await png.FlushAsync();
            stream.Seek(0);
            using var reader = new DataReader(stream.GetInputStreamAt(0));
            var bytes = new byte[await reader.LoadAsync((uint)stream.Size)];
            reader.ReadBytes(bytes);
            token.ThrowIfCancellationRequested();
            var temp = destination + ".tmp";
            await File.WriteAllBytesAsync(temp, bytes, token);
            File.Move(temp, destination, true);
            return;
        }
    }

    private static bool HasPicture(SoftwareBitmap image)
    {
        // Ignore window chrome and pillarboxing. Skip blank and nearly uniform startup frames.
        var pixels = new Windows.Storage.Streams.Buffer((uint)(image.PixelWidth * image.PixelHeight * 4));
        image.CopyToBuffer(pixels);
        using var reader = DataReader.FromBuffer(pixels);
        var data = new byte[pixels.Length];
        reader.ReadBytes(data);
        int min = 765, max = 0, bright = 0;
        for (int y = 10; y < 90; y += 2)
            for (int x = 20; x < 80; x += 2)
            {
                int i = 4 * ((y * image.PixelHeight / 100) * image.PixelWidth + x * image.PixelWidth / 100);
                int intensity = data[i] + data[i + 1] + data[i + 2];
                if (intensity > 110) bright++;
                min = Math.Min(min, intensity);
                max = Math.Max(max, intensity);
            }
        return bright > 40 && max - min > 120;
    }

    private static IDirect3DDevice CreateDevice()
    {
        // Hardware driver, BGRA support, D3D11 SDK version.
        Marshal.ThrowExceptionForHR(D3D11CreateDevice(0, 1, 0, 32, 0, 0, 7, out var d3d, 0, 0));
        try
        {
            var iid = new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(d3d, in iid, out var dxgi));
            try
            {
                Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(dxgi, out var device));
                try { return MarshalInterface<IDirect3DDevice>.FromAbi(device); }
                finally { Marshal.Release(device); }
            }
            finally { Marshal.Release(dxgi); }
        }
        finally { Marshal.Release(d3d); }
    }

    [ComImport, Guid("3628e81b-3cac-4c60-b7f4-23ce0e0c3356"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IGraphicsCaptureItemInterop
    {
        nint CreateForWindow(nint window, ref Guid iid);
    }

    [DllImport("d3d11.dll")]
    private static extern int D3D11CreateDevice(nint adapter, int driver, nint software, uint flags,
        nint levels, uint count, uint sdk, out nint device, nint level, nint context);

    [DllImport("d3d11.dll")]
    private static extern int CreateDirect3D11DeviceFromDXGIDevice(nint dxgi, out nint device);
}
