using System;
using System.Linq;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Settings.Layouts;
using Common.Devices;

namespace AuroraRgb.Modules.Layouts;

internal sealed class KeyboardLayoutGeometry
{
    public KeyPosition[] Keys { get; }
    public CanvasGridProperties Grid { get; }

    public KeyboardLayoutGeometry(VirtualGroup group)
    {
        var keys = group.GroupedKeys.OrderBy(key => key.ZIndex).ToArray();
        Keys = new KeyPosition[keys.Length];
        double currentX = 0, currentY = 0;
        double baselineX = 0, baselineY = 0;

        for (var index = 0; index < keys.Length; index++)
        {
            var key = keys[index];
            var x = key.MarginLeft + (key.AbsoluteLocation ? 0 : currentX);
            var y = key.MarginTop + (key.AbsoluteLocation ? 0 : currentY);
            Keys[index] = new KeyPosition(key, x, y);

            if (key.Tag == DeviceKeys.ESC)
            {
                baselineX = x;
                baselineY = y;
            }

            if (key.AbsoluteLocation)
                continue;

            currentX += Math.Max(0, key.Width + key.MarginLeft);
            currentY += Math.Max(0, key.MarginTop);
            if (key.LineBreak)
            {
                currentY += 37;
                currentX = 0;
            }
        }

        Grid = keys.Length == 0
            ? new CanvasGridProperties(0, 0, 850, 200)
            : new CanvasGridProperties((float)baselineX, (float)baselineY, group.Region.Width, group.Region.Height);
    }

    public readonly record struct KeyPosition(KeyboardKey Key, double X, double Y);
}
