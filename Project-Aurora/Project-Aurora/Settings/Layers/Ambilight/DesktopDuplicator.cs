// Based on https://github.com/sharpdx/SharpDX-Samples/blob/master/Desktop/Direct3D11.1/ScreenCapture/Program.cs

using System;
using System.Drawing;
using System.Drawing.Imaging;
using Common.Utils;
using SharpDX;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using Device = SharpDX.Direct3D11.Device;
using MapFlags = SharpDX.Direct3D11.MapFlags;

namespace AuroraRgb.Settings.Layers.Ambilight;

public sealed class DesktopDuplicator : IDisposable
{
    public bool IsDisposed { get; private set; }

    private readonly Device _device;
    private readonly Texture2D _desktopImageTexture;
    private OutputDuplication? _duplication;
    private readonly Output5 _output;
    private readonly bool _ownsOutput;

    internal DesktopDuplicator(Output5 output, bool ownsOutput)
    {
        _output = output;
        _ownsOutput = ownsOutput;
        using var adapter = output.GetParent<Adapter>();
        _device = new Device(adapter);
        
        Global.logger.Information("Starting desktop duplicator");
        if (Global.isDebug)
        {
            _device.ExceptionMode = 1;
        }
        var textureDesc = new Texture2DDescription
        {
            CpuAccessFlags = CpuAccessFlags.Read,
            BindFlags = BindFlags.None,
            Format = Format.B8G8R8A8_UNorm,
            Width = Math.Abs(output.Description.DesktopBounds.Right - output.Description.DesktopBounds.Left),
            Height = Math.Abs(output.Description.DesktopBounds.Bottom - output.Description.DesktopBounds.Top),
            OptionFlags = ResourceOptionFlags.Guarded,
            MipLevels = 1,
            ArraySize = 1,
            SampleDescription = { Count = 1, Quality = 0 },
            Usage = ResourceUsage.Staging,
        };

        try
        {
            _desktopImageTexture = new Texture2D(_device, textureDesc);
            _output.Disposing += OutputDisposing;
        }
        catch
        {
            _device.Dispose();
            throw;
        }
    }

    private OutputDuplication CreateDuplication()
    {
        try
        {
            try
            {
                return _output.DuplicateOutput1(_device, 0, 1, [Format.B8G8R8A8_UNorm]);
            }
            catch (SharpDXException e) when (e.Descriptor == SharpDX.DXGI.ResultCode.Unsupported)
            {
                return _output.DuplicateOutput(_device);
            }
        }
        catch
        {
            DesktopUtils.ResetDpiAwareness();
            throw;
        }
    }

    public Bitmap? Capture(Rectangle desktopRegion, Bitmap screenBitmap, int timeout)
    {
        if (IsDisposed || _device.IsDisposed) 
            return null;

        try
        {
            var duplication = _duplication ??= CreateDuplication();
            var result = duplication.TryAcquireNextFrame(timeout, out var frameInformation, out var desktopResource);
            result.CheckError();
            try
            {
                using (desktopResource)
                {
                    if (frameInformation.LastPresentTime == 0)
                        return null;

                    using var texture = desktopResource.QueryInterface<Texture2D>();
                    var context = _device.ImmediateContext;
                    var sourceRegion = new ResourceRegion(desktopRegion.Left, desktopRegion.Top, 0, desktopRegion.Right, desktopRegion.Bottom, 1);
                    context.CopySubresourceRegion(texture, 0, sourceRegion, _desktopImageTexture, 0);

                    var mapped = context.MapSubresource(_desktopImageTexture, 0, MapMode.Read, MapFlags.None);
                    try
                    {
                        return mapped.IsEmpty ? null : ProcessFrame(mapped, desktopRegion, screenBitmap);
                    }
                    finally
                    {
                        context.UnmapSubresource(_desktopImageTexture, 0);
                    }
                }
            }
            finally
            {
                duplication.ReleaseFrame();
            }
        }
        catch (SharpDXException e) when (e.Descriptor == SharpDX.DXGI.ResultCode.WaitTimeout)
        {
            Global.logger.Information("Timeout of {Timeout}ms exceeded while acquiring next frame", timeout);
            return null;
        }
        catch (SharpDXException e) when (e.Descriptor == SharpDX.DXGI.ResultCode.AccessLost)
        {
            // Can happen when going fullscreen / exiting fullscreen
            Global.logger.Information(e, "DesktopDuplicator access lost");
            _duplication?.Dispose();
            _duplication = null;
            return null;
        }
        catch (SharpDXException e) when (e.Descriptor == SharpDX.DXGI.ResultCode.AccessDenied)
        {
            // Happens when locking PC
            return null;
        }
        catch (SharpDXException e) when (e.Descriptor == SharpDX.DXGI.ResultCode.InvalidCall)
        {
            Global.logger.Information(e, "DesktopDuplicator InvalidCall");
            return null;
        }
        catch (SharpDXException e) when (e.ResultCode.Failure)
        {
            Global.logger.Warning(e, "SharpDX exception in DesktopDuplicator");
            return null;
        }
    }

    private static Bitmap ProcessFrame(DataBox mapSource, Rectangle rect, Bitmap frame)
    {
        var sourcePtr = mapSource.DataPointer;
        var sourceRowPitch = mapSource.RowPitch;

        // Copy pixels from screen capture Texture to GDI bitmap
        var mapDest = frame.LockBits(rect with {X = 0, Y = 0}, ImageLockMode.WriteOnly, frame.PixelFormat);

        var destPtr = mapDest.Scan0;
        var stride = mapDest.Stride;
        
        try
        {
            for (var y = 0; y < rect.Height; y++)
            {
                Utilities.CopyMemory(destPtr, sourcePtr, stride);
                sourcePtr = IntPtr.Add(sourcePtr, sourceRowPitch);
                destPtr = IntPtr.Add(destPtr, stride);
            }
        }
        finally
        {
            frame.UnlockBits(mapDest);
        }

        return frame;
    }

    private void OutputDisposing(object? sender, EventArgs e)
    {
        DisposeCaptureResources();
    }

    public void Dispose()
    {
        if (IsDisposed)
            return;

        DisposeCaptureResources();
        if (_ownsOutput)
            _output.Dispose();
    }

    private void DisposeCaptureResources()
    {
        if (IsDisposed)
            return;

        IsDisposed = true;
        _output.Disposing -= OutputDisposing;
        _duplication?.Dispose();
        _desktopImageTexture.Dispose();
        _device.Dispose();
    }
}
