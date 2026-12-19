using System;
using System.Globalization;
using System.Windows.Data;
using DrawingColor = System.Drawing.Color;
using MediaColor = System.Windows.Media.Color;

namespace ColorBox.Utils;

internal static class WpfColorAdapter
{
    public static DrawingColor ToDrawingColor(this MediaColor color) => DrawingColor.FromArgb(color.A, color.R, color.G, color.B);
    public static MediaColor ToMediaColor(this DrawingColor color) => MediaColor.FromArgb(color.A, color.R, color.G, color.B);
}

internal sealed class DrawingColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is DrawingColor color ? color.ToMediaColor() : Binding.DoNothing;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is MediaColor color ? color.ToDrawingColor() : Binding.DoNothing;
}
