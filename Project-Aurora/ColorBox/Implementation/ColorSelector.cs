using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using ColorBox.Editing;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ColorBox.Implementation;

[INotifyPropertyChanged(IncludeAdditionalHelperMethods = false)]
internal abstract partial class ColorSelector : FrameworkElement
{
    private BrushEditor? _subscribedEditor;

    protected ColorSelector()
    {
        DataContextChanged += (_, _) =>
        {
            if (IsLoaded)
                ObserveEditor(Editor);

            Refresh(null);
        };
        Loaded += (_, _) =>
        {
            ObserveEditor(Editor);
            Refresh(null);
        };
        Unloaded += (_, _) => ObserveEditor(null);
        SizeChanged += (_, _) => Refresh(null);
    }

    protected BrushEditor? Editor => DataContext as BrushEditor;

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (Editor is { } editor)
        {
            Edit(editor, e.GetPosition(this));
            CaptureMouse();
        }

        base.OnMouseLeftButtonDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed && Editor is { } editor)
            Edit(editor, e.GetPosition(this));

        base.OnMouseMove(e);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        ReleaseMouseCapture();
        base.OnMouseLeftButtonUp(e);
    }

    protected abstract void Edit(BrushEditor editor, Point position);
    protected abstract void Refresh(string? propertyName);

    private void ObserveEditor(BrushEditor? editor)
    {
        if (ReferenceEquals(_subscribedEditor, editor))
            return;

        if (_subscribedEditor != null)
            _subscribedEditor.PropertyChanged -= EditorPropertyChanged;

        _subscribedEditor = editor;
        if (_subscribedEditor != null)
            _subscribedEditor.PropertyChanged += EditorPropertyChanged;
    }

    private void EditorPropertyChanged(object? sender, PropertyChangedEventArgs e) => Refresh(e.PropertyName);
}
