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

internal sealed class AlphaSelector : ColorSelector
{
    private static readonly Brush Ramp = CreateRamp();

    public double AlphaOffset => ActualHeight * (1 - (Editor?.Alpha ?? 1));

    protected override void OnRender(DrawingContext dc) =>
        dc.DrawRectangle(Ramp, null, new Rect(0, 0, ActualWidth, ActualHeight));

    protected override void Edit(BrushEditor editor, Point position)
    {
        if (ActualHeight > 0)
            editor.Alpha = 1 - position.Y / ActualHeight;
    }

    protected override void Refresh(string? propertyName)
    {
        if (propertyName is null or nameof(BrushEditor.Alpha))
            OnPropertyChanged(nameof(AlphaOffset));
    }

    private static Brush CreateRamp()
    {
        var brush = new LinearGradientBrush(Colors.Black, Color.FromArgb(0, 0, 0, 0), new Point(0, 0), new Point(0, 1));
        brush.Freeze();
        return brush;
    }
}
