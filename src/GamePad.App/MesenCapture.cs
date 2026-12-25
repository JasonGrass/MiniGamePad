using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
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
    public async Task<CoverCaptureResult> CaptureAsync(Process process, long startedAt, CancellationToken token)
    {
        var failed = new CoverCaptureResult(CoverQuality.Failed, []);
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 18362)
            || !GraphicsCaptureSession.IsSupported()) return failed;

        long Elapsed() => Environment.TickCount64 - startedAt;
        nint window;
        do
        {
            await Task.Delay(100, token);
            process.Refresh();
            if (process.HasExited || Elapsed() >= CoverCaptureStrategy.TimeoutMs) return failed;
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
        var strategy = new CoverCaptureStrategy();
        long readyAt = Elapsed() + CoverCaptureStrategy.WindowSettleMs;
        SoftwareBitmap? candidate = null;
        byte[] pixels = [];
        try
        {
            while (true)
            {
                long remaining = CoverCaptureStrategy.TimeoutMs - Elapsed();
                if (remaining <= 0) break;
                await Task.Delay((int)Math.Min(CoverCaptureStrategy.SampleIntervalMs, remaining), token);
                if (process.HasExited) return failed;
                if (Elapsed() >= CoverCaptureStrategy.TimeoutMs) break;
                using var frame = LatestFrame(pool);
                if (frame == null || frame.ContentSize.Width < 160 || frame.ContentSize.Height < 120) continue;
                if (frame.ContentSize.Width != size.Width || frame.ContentSize.Height != size.Height)
                {
                    // Fullscreen transitions invalidate both the surface and the stability interval.
                    size = frame.ContentSize;
                    frame.Dispose();
                    pool.Recreate(device, format, 2, size);
                    readyAt = Elapsed() + CoverCaptureStrategy.WindowSettleMs;
                    strategy = new CoverCaptureStrategy();
                    candidate?.Dispose();
                    candidate = null;
                    continue;
                }
                if (Elapsed() < readyAt) continue;
                var bitmap = await SoftwareBitmap.CreateCopyFromSurfaceAsync(frame.Surface).AsTask(token);
                try
                {
                    int length = checked(bitmap.PixelWidth * bitmap.PixelHeight * 4);
                    if (pixels.Length != length) pixels = new byte[length];
                    bitmap.CopyToBuffer(pixels.AsBuffer());
                    if (strategy.Observe(Elapsed(), MemoryMarshal.Cast<byte, uint>(pixels),
                        bitmap.PixelWidth, bitmap.PixelHeight))
                    {
                        candidate?.Dispose();
                        candidate = bitmap;
                    }
                }
                finally
                {
                    if (bitmap != candidate) bitmap.Dispose();
                }
                if (strategy.Quality == CoverQuality.Stable) break;
            }

            if (candidate == null || process.HasExited) return failed;
            return new(strategy.Quality, await EncodeAsync(candidate, token));
        }
        finally { candidate?.Dispose(); }
    }

    private static Direct3D11CaptureFrame? LatestFrame(Direct3D11CaptureFramePool pool)
    {
        // The two-slot pool can queue an earlier scene between samples.
        var first = pool.TryGetNextFrame();
        if (first == null) return null;
        if (pool.TryGetNextFrame() is not { } latest) return first;
        first.Dispose();
        return latest;
    }

    private static async Task<byte[]> EncodeAsync(SoftwareBitmap bitmap, CancellationToken token)
    {
        using var stream = new InMemoryRandomAccessStream();
        var png = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream).AsTask(token);
        png.SetSoftwareBitmap(bitmap);
        if (bitmap.PixelWidth > 640)
        {
            png.BitmapTransform.ScaledWidth = 640;
            png.BitmapTransform.ScaledHeight = (uint)(640 * bitmap.PixelHeight / bitmap.PixelWidth);
        }
        await png.FlushAsync().AsTask(token);
        stream.Seek(0);
        using var reader = new DataReader(stream.GetInputStreamAt(0));
        var bytes = new byte[await reader.LoadAsync((uint)stream.Size).AsTask(token)];
        reader.ReadBytes(bytes);
        return bytes;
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
