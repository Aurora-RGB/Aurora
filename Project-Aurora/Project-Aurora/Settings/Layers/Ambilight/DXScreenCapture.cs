using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using SharpDX.DXGI;
using SharpDX.Mathematics.Interop;

namespace AuroraRgb.Settings.Layers.Ambilight;

internal sealed class DxScreenCapture : IScreenCapture
{
    public event EventHandler<Bitmap>? ScreenshotTaken;
    
    private static readonly Dictionary<Output5, DesktopDuplicator> Duplicators = new();
    private static readonly Lock Lock = new();
    private static readonly List<Output5> Outputs = [];
    private static Factory1? _factory;
    private static int _captureCount;
    
    private Rectangle _currentBounds = Rectangle.Empty;
    private Output5? _currentOutput;
    private DesktopDuplicator? _desktopDuplicator;
    private bool _disposed;

    public DxScreenCapture()
    {
        lock (Lock)
            _captureCount++;
    }

    public void Capture(Rectangle desktopRegion, Bitmap bitmap)
    {
        lock (Lock)
        {
            if (_disposed)
                return;

            SetTarget(desktopRegion);
            CaptureLocked(bitmap);
        }
    }

    private void CaptureLocked(Bitmap bitmap)
    {
        try
        {
            if (_currentBounds.IsEmpty)
                return;
            
            var capture = _desktopDuplicator?.Capture(_currentBounds, bitmap, 5000);
            if (capture == null)
            {
                if (_desktopDuplicator?.IsDisposed ?? false)
                {
                    _desktopDuplicator = null;
                }

                return;
            }
            ScreenshotTaken?.Invoke(this, capture);
        }
        catch(Exception e)
        {
            Global.logger.Error(e, "DX Screenshot Error");
            Thread.Sleep(2000);
        }
    }

    private void SetTarget(Rectangle captureRegion)
    {
        var outputs = GetOutputs();
        var currentOutput = outputs.Find(output => RectangleContains(output.Description.DesktopBounds, captureRegion));

        if (currentOutput == null)
        {
            _currentBounds = Rectangle.Empty;
            _currentOutput = null;
            _desktopDuplicator = null;
            return;
        }

        var desktopBounds = currentOutput.Description.DesktopBounds;
        var x = Math.Max(desktopBounds.Left, captureRegion.Left - desktopBounds.Left);
        var y = Math.Max(desktopBounds.Top, captureRegion.Top - desktopBounds.Top);
        var screenWindowRectangle = new Rectangle(
            x,
            y,
            Math.Min(captureRegion.Width, captureRegion.Width - captureRegion.Right + desktopBounds.Right),
            Math.Min(captureRegion.Height, captureRegion.Height - captureRegion.Bottom + desktopBounds.Bottom)
        );

        if (ReferenceEquals(currentOutput, _currentOutput) && screenWindowRectangle == _currentBounds &&
            _desktopDuplicator is { IsDisposed: false })
        {
            return;
        }

        if (!Duplicators.TryGetValue(currentOutput, out var duplicator))
        {
            duplicator = new DesktopDuplicator(currentOutput, ownsOutput: false);
            Duplicators.Add(currentOutput, duplicator);
        }

        _currentBounds = screenWindowRectangle;
        _currentOutput = currentOutput;
        _desktopDuplicator = duplicator;
    }

    public IEnumerable<string> GetDisplays()
    {
        lock (Lock)
        {
            if (_disposed)
                return [];

            return GetOutputs().Select((output, index) =>
            {
                var b = output.Description.DesktopBounds;
                return $"Display {index + 1}: X:{b.Left}, Y:{b.Top}, W:{b.Right - b.Left}, H:{b.Bottom - b.Top}";
            }).ToArray();
        }
    }

    private static List<Output5> GetOutputs()
    {
        if (_factory != null && _factory.IsCurrent)
            return Outputs;

        DisposeOutputs();
        _factory = new Factory1();
        try
        {
            foreach (var adapter in _factory.Adapters1)
            {
                using (adapter)
                {
                    foreach (var output in adapter.Outputs)
                    {
                        using (output)
                            Outputs.Add(output.QueryInterface<Output5>());
                    }
                }
            }
        }
        catch
        {
            DisposeOutputs();
            throw;
        }

        return Outputs;
    }

    private static void DisposeOutputs()
    {
        foreach (var duplicator in Duplicators.Values)
            duplicator.Dispose();
        Duplicators.Clear();

        foreach (var output in Outputs)
            output.Dispose();
        Outputs.Clear();

        _factory?.Dispose();
        _factory = null;
    }

    private static bool RectangleContains(RawRectangle containingRectangle, Rectangle rec)
    {
        var center = rec.Location + rec.Size / 2;
        return containingRectangle.Left <= center.X && containingRectangle.Right > center.X &&
               containingRectangle.Top <= center.Y && containingRectangle.Bottom > center.Y;
    }

    public void Dispose()
    {
        lock (Lock)
        {
            if (_disposed)
                return;

            _disposed = true;
            _desktopDuplicator = null;
            _currentOutput = null;
            if (--_captureCount == 0)
                DisposeOutputs();
        }
    }
}
