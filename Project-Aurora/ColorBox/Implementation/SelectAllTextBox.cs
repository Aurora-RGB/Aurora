using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ColorBox.Implementation;

internal sealed class SelectAllTextBox : TextBox
{
    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        SelectAll();
    }

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        if (!IsKeyboardFocusWithin)
        {
            Focus();
            e.Handled = true;
        }
    }
}
