using System;
using System.Drawing;

namespace AuroraRgb.BrushAdapters;

public interface IAuroraBrush : IDisposable
{
    public Brush GetBrush();
}