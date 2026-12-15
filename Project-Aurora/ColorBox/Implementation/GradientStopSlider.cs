/*****************   NCore Softwares Pvt. Ltd., India   **************************

   ColorBox

   Copyright (C) 2013 NCore Softwares Pvt. Ltd.

   This program is provided to you under the terms of the Microsoft Public
   License (Ms-PL) as published at http://colorbox.codeplex.com/license

***********************************************************************************/

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ColorBox.Implementation;

class GradientStopSlider : Slider
{
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);

        if (ColorBox is { } colorBox && SelectedGradient is { } selected)
        {
            var wasUpdatingBrush = colorBox._UpdateBrush;
            var wasSettingBrushInternally = colorBox._BrushSetInternally;
            colorBox._UpdateBrush = false;
            colorBox._BrushSetInternally = true;
            try
            {
                colorBox.SelectedGradient = selected;
                colorBox.Color = selected.Color;
            }
            finally
            {
                colorBox._UpdateBrush = wasUpdatingBrush;
                colorBox._BrushSetInternally = wasSettingBrushInternally;
            }
        }
    }

    protected override void OnValueChanged(double oldValue, double newValue)
    {
        base.OnValueChanged(oldValue, newValue);

        if (ColorBox is { } colorBox)
            colorBox.SetBrush();
    }

    public ColorBox? ColorBox
    {
        get => (ColorBox?)GetValue(ColorBoxProperty);
        set => SetValue(ColorBoxProperty, value);
    }
    public static readonly DependencyProperty ColorBoxProperty =
        DependencyProperty.Register(nameof(ColorBox), typeof(ColorBox), typeof(GradientStopSlider));

    public GradientStop? SelectedGradient
    {
        get => (GradientStop?)GetValue(SelectedGradientProperty);
        set => SetValue(SelectedGradientProperty, value);
    }
    public static readonly DependencyProperty SelectedGradientProperty =
        DependencyProperty.Register(nameof(SelectedGradient), typeof(GradientStop), typeof(GradientStopSlider));
}