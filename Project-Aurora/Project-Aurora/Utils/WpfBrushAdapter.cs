using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using AuroraRgb.EffectsEngine;
using Point = System.Windows.Point;
using PointF = System.Drawing.PointF;

namespace AuroraRgb.Utils;

public static class WpfBrushAdapter
{
    public static EffectBrush ToEffectBrush(this Brush? brush) => brush switch
    {
        SolidColorBrush solid => new EffectBrush(EffectBrush.BrushType.Solid, EffectBrush.BrushWrap.Repeat)
        {
            End = PointF.Empty,
            ColorGradients = EffectBrush.PadGradientStops([KeyValuePair.Create(0.0, solid.Color.ToDrawingColor())])
        },
        LinearGradientBrush linear => new EffectBrush(EffectBrush.BrushType.Linear, ToBrushWrap(linear.SpreadMethod))
        {
            Start = new PointF((float)linear.StartPoint.X, (float)linear.StartPoint.Y),
            End = new PointF((float)linear.EndPoint.X, (float)linear.EndPoint.Y),
            ColorGradients = ReadGradientStops(linear)
        },
        RadialGradientBrush radial => new EffectBrush(EffectBrush.BrushType.Radial, ToBrushWrap(radial.SpreadMethod))
        {
            End = new PointF((float)radial.RadiusX * 2f, (float)radial.RadiusY * 2f),
            Center = new PointF((float)radial.Center.X, (float)radial.Center.Y),
            ColorGradients = ReadGradientStops(radial)
        },
        _ => new EffectBrush(EffectBrush.BrushType.None)
        {
            End = PointF.Empty,
            ColorGradients = EffectBrush.PadGradientStops([])
        }
    };

    public static Brush ToMediaBrush(this EffectBrush brush)
    {
        switch (brush.Type)
        {
            case EffectBrush.BrushType.Solid:
                var solid = new SolidColorBrush(brush.ColorGradients[0.0].ToMediaColor());
                solid.Freeze();
                return solid;
            case EffectBrush.BrushType.Linear:
                return new LinearGradientBrush(CreateGradientStops(brush))
                {
                    StartPoint = new Point(brush.Start.X, brush.Start.Y),
                    EndPoint = new Point(brush.End.X, brush.End.Y),
                    SpreadMethod = ToSpreadMethod(brush.Wrap)
                };
            case EffectBrush.BrushType.Radial:
                return new RadialGradientBrush(CreateGradientStops(brush))
                {
                    Center = new Point(brush.Center.X, brush.Center.Y),
                    RadiusX = brush.End.X / 2.0,
                    RadiusY = brush.End.Y / 2.0,
                    SpreadMethod = ToSpreadMethod(brush.Wrap)
                };
            default:
                return Brushes.Red;
        }
    }

    public static LinearGradientBrush ToMediaBrush(this ColorStopCollection colors) =>
        new(new GradientStopCollection(colors.GetGradientStops()
            .Select(stop => new GradientStop(stop.Value.ToMediaColor(), stop.Key))));

    public static ColorStopCollection ToColorStops(this Brush brush) => brush switch
    {
        GradientBrush gradient => new ColorStopCollection(gradient.GradientStops
            .DistinctBy(stop => stop.Offset)
            .Select(stop => KeyValuePair.Create((float)stop.Offset, stop.Color.ToDrawingColor()))),
        SolidColorBrush solid => new ColorStopCollection { { 0f, solid.Color.ToDrawingColor() } },
        _ => throw new InvalidOperationException($"Brush of type '{brush.GetType().Name}' could not be converted to a ColorStopCollection.")
    };

    private static IReadOnlyDictionary<double, System.Drawing.Color> ReadGradientStops(GradientBrush brush) =>
        EffectBrush.PadGradientStops(brush.GradientStops
            .Where(stop => (float)stop.Offset is >= 0f and <= 1f)
            .DistinctBy(stop => stop.Offset)
            .Select(stop => KeyValuePair.Create(stop.Offset, stop.Color.ToDrawingColor())));

    private static GradientStopCollection CreateGradientStops(EffectBrush brush) =>
        new(brush.ColorGradients.Select(stop => new GradientStop(stop.Value.ToMediaColor(), stop.Key)));

    private static EffectBrush.BrushWrap ToBrushWrap(GradientSpreadMethod method) => method switch
    {
        GradientSpreadMethod.Repeat => EffectBrush.BrushWrap.Repeat,
        GradientSpreadMethod.Reflect => EffectBrush.BrushWrap.Reflect,
        _ => EffectBrush.BrushWrap.None
    };

    private static GradientSpreadMethod ToSpreadMethod(EffectBrush.BrushWrap wrap) => wrap switch
    {
        EffectBrush.BrushWrap.Repeat => GradientSpreadMethod.Repeat,
        EffectBrush.BrushWrap.Reflect => GradientSpreadMethod.Reflect,
        _ => GradientSpreadMethod.Pad
    };
}
