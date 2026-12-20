using System;
using System.Globalization;
using System.Windows.Data;

namespace AuroraRgb.Settings;

public class PluginEnabledConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var plugin = (IPlugin)value;
        return plugin.Enabled();
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
