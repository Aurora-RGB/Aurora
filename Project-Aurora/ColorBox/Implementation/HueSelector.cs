/*****************   NCore Softwares Pvt. Ltd., India   **************************

   ColorBox

   Copyright (C) 2013 NCore Softwares Pvt. Ltd.

   This program is provided to you under the terms of the Microsoft Public
   License (Ms-PL) as published at http://colorbox.codeplex.com/license

***********************************************************************************/

using System.Windows;
using System.Windows.Media;
using ColorBox.Editing;

namespace ColorBox.Implementation;

internal sealed class HueSelector : ColorSelector
{
    private static readonly Brush Ramp = CreateRamp();

    public double HueOffset => ActualHeight * (1 - (Editor?.Hue ?? 0));

    protected override void OnRender(DrawingContext dc) =>
        dc.DrawRectangle(Ramp, null, new Rect(0, 0, ActualWidth, ActualHeight));

    protected override void Edit(BrushEditor editor, Point position)
    {
        if (ActualHeight > 0)
            editor.Hue = 1 - position.Y / ActualHeight;
    }

    protected override void Refresh(string? propertyName)
    {
        if (propertyName is null or nameof(BrushEditor.Hue))
            OnPropertyChanged(nameof(HueOffset));
    }

    private static Brush CreateRamp()
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
            GradientStops =
            [
                new GradientStop(Colors.Red, 1),
                new GradientStop(Colors.Yellow, 0.85),
                new GradientStop(Colors.Lime, 0.76),
                new GradientStop(Colors.Cyan, 0.50),
                new GradientStop(Colors.Blue, 0.33),
                new GradientStop(Colors.Magenta, 0.16),
                new GradientStop(Colors.Red, 0)
            ]
        };
        brush.Freeze();
        return brush;
    }
}
