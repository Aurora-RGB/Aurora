using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Settings.Overrides.Logic;
using Color = System.Drawing.Color;

namespace AuroraRgb.Settings.Overrides;

public partial class Control_OverridesEditor
{
    public Layer? Layer => (DataContext as OverridesEditorViewModel)?.Layer;

    public Control_OverridesEditor()
    {
        InitializeComponent();
    }

    private void HelpButton_Click(object? sender, RoutedEventArgs e)
    {
        Process.Start("explorer", @"https://aurora-rgb.github.io/Docs/advanced-topics/overrides-system/");
    }
}

public sealed class OverrideLogicControlConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        (value as IOverrideLogic)?.GetControl();

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>
/// Simple converter to convert a type to it's name (instead of using ToString beacuse that gives the fully qualified name).
/// </summary>
public class PrettyTypeNameConverter : IValueConverter {
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => (value as Type)?.Name;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotImplementedException();
}

/// <summary>
/// Simple converter to convert a type to a pretty icon used in the list.
/// </summary>
public class TypeToIconConverter : IValueConverter {
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) {
        const string defaultImage = "icons8-diamonds-30.png";
        if (value == null)
        {
            return new BitmapImage(new Uri($"/AuroraRgb;component/Resources/{defaultImage}", UriKind.Relative));
        }

        var imageName = new Dictionary<Type, string> {
            { typeof(bool), "icons8-checked-checkbox-30.png" },
            { typeof(int), "icons8-numbers-30.png" },
            { typeof(long), "icons8-numbers-30.png" },
            { typeof(float), "icons8-numbers-30.png" },
            { typeof(double), "icons8-numbers-30.png" },
            { typeof(string), "icons8-font-size-30.png" },
            { typeof(Color), "icons8-paint-palette-30.png" },
            { typeof(KeySequence), "icons8-keyboard-30.png" }
        }.GetValueOrDefault((Type)value, defaultImage);
        return new BitmapImage(new Uri($"/AuroraRgb;component/Resources/{imageName}", UriKind.Relative));
    }
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotImplementedException();
}

/// <summary>
/// Simple converter that returns true if the given property has a value or false if it is null.
/// </summary>
public class HasValueToBoolConverter : IValueConverter {
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value != null;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotImplementedException();
}
