/*****************   NCore Softwares Pvt. Ltd., India   **************************

   ColorBox

   Copyright (C) 2013 NCore Softwares Pvt. Ltd.

   This program is provided to you under the terms of the Microsoft Public
   License (Ms-PL) as published at http://colorbox.codeplex.com/license

***********************************************************************************/

using System;
using System.Windows;
using System.Windows.Controls;

namespace ColorBox.Implementation;

internal class Spinner : ContentControl
{
    static Spinner()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Spinner), new FrameworkPropertyMetadata(typeof(Spinner)));
    }

    public static readonly DependencyProperty ValidSpinDirectionProperty = DependencyProperty.Register(nameof(ValidSpinDirection), typeof(ValidSpinDirections), typeof(Spinner), new PropertyMetadata(ValidSpinDirections.Increase | ValidSpinDirections.Decrease, OnValidSpinDirectionPropertyChanged));
    public ValidSpinDirections ValidSpinDirection
    {
        get => (ValidSpinDirections)GetValue(ValidSpinDirectionProperty);
        set => SetValue(ValidSpinDirectionProperty, value);
    }
    public static void OnValidSpinDirectionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
    }

    public event EventHandler<SpinEventArgs>? Spin;
}