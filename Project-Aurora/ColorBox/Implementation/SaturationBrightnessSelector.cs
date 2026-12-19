/*****************   NCore Softwares Pvt. Ltd., India   **************************

   ColorBox

   Copyright (C) 2013 NCore Softwares Pvt. Ltd.

   This program is provided to you under the terms of the Microsoft Public
   License (Ms-PL) as published at http://colorbox.codeplex.com/license

***********************************************************************************/

using System.Windows;
using System.Windows.Media;
using ColorBox.Editing;
using ColorBox.Utils;

namespace ColorBox.Implementation;

internal sealed class SaturationBrightnessSelector : ColorSelector
{
    private static readonly Brush BrightnessRamp = CreateBrightnessRamp();

    public double SaturationOffset => ActualWidth * (Editor?.Saturation ?? 0);
    public double BrightnessOffset => ActualHeight * (1 - (Editor?.Brightness ?? 0));

    protected override void OnRender(DrawingContext dc)
    {
        var bounds = new Rect(0, 0, ActualWidth, ActualHeight);
        var saturationRamp = new LinearGradientBrush(
            Colors.White, ColorHelper.ColorFromHsb(Editor?.Hue ?? 0, 1, 1).ToMediaColor(), new Point(0, 0), new Point(1, 0));
        dc.DrawRectangle(saturationRamp, null, bounds);
        dc.DrawRectangle(BrightnessRamp, null, bounds);
    }

    protected override void Edit(BrushEditor editor, Point position)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0)
            return;

        editor.Saturation = position.X / ActualWidth;
        editor.Brightness = 1 - position.Y / ActualHeight;
    }

    protected override void Refresh(string? propertyName)
    {
        if (propertyName is null or nameof(BrushEditor.Hue))
            InvalidateVisual();
        if (propertyName is null or nameof(BrushEditor.Saturation))
            OnPropertyChanged(nameof(SaturationOffset));
        if (propertyName is null or nameof(BrushEditor.Brightness))
            OnPropertyChanged(nameof(BrightnessOffset));
    }

    private static Brush CreateBrightnessRamp()
    {
        var brush = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, new Point(0, 0), new Point(0, 1));
        brush.Freeze();
        return brush;
    }
}
