using System.Windows;
using System.Windows.Media;

namespace ColorBox.Implementation;

public class BrushChangedEventArgs(RoutedEvent routedEvent, Brush? brush) : RoutedEventArgs(routedEvent)
{
    public Brush? Brush { get; set; } = brush;
}