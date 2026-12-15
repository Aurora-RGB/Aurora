/*****************   NCore Softwares Pvt. Ltd., India   **************************

   ColorBox

   Copyright (C) 2013 NCore Softwares Pvt. Ltd.

   This program is provided to you under the terms of the Microsoft Public
   License (Ms-PL) as published at http://colorbox.codeplex.com/license

***********************************************************************************/

using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ColorBox.Implementation;

class GradientStopAdder : Button
{
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);

        if (e.Source is GradientStopAdder button && ColorBox is { Gradients: { } gradients } colorBox)
        {
            var offset = Mouse.GetPosition(button).X / button.ActualWidth;
            var stop = new GradientStop(GetColorFromImage(e.GetPosition(this)), offset);
            gradients.Add(stop);
            colorBox.SelectedGradient = stop;
            colorBox.Color = stop.Color;
            colorBox.SetBrush();
        }
    }

    Color GetColorFromImage(Point p)
    {
        try
        {
            var bounds = VisualTreeHelper.GetDescendantBounds(this);
            var rtb = new RenderTargetBitmap((int)bounds.Width, (int)bounds.Height, 96, 96, PixelFormats.Default);
            rtb.Render(this);

            byte[] arr;
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(rtb));
            using (var stream = new System.IO.MemoryStream())
            {
                png.Save(stream);
                arr = stream.ToArray();
            }

            BitmapSource bitmap = BitmapFrame.Create(new System.IO.MemoryStream(arr));

            var pixels = new byte[4];
            var cb = new CroppedBitmap(bitmap, new Int32Rect((int)p.X, (int)p.Y, 1, 1));
            cb.CopyPixels(pixels, 4, 0);
            return Color.FromArgb(pixels[3], pixels[2], pixels[1], pixels[0]);
        }
        catch (Exception)
        {
            return ColorBox?.Color ?? Colors.Transparent;
        }
    }
        
    public ColorBox? ColorBox
    {
        get => (ColorBox?)GetValue(ColorBoxProperty);
        set => SetValue(ColorBoxProperty, value);
    }
    public static readonly DependencyProperty ColorBoxProperty =
        DependencyProperty.Register(nameof(ColorBox), typeof(ColorBox), typeof(GradientStopAdder));       
}