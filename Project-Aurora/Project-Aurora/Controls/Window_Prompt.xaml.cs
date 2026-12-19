using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using AuroraRgb.Utils;
using CommunityToolkit.Mvvm.ComponentModel;
using PropertyChanged;

namespace AuroraRgb.Controls;

public partial class Window_Prompt : IDisposable
{
    private readonly TransparencyComponent _transparencyComponent;
    private readonly PromptViewModel _viewModel = new();

    public Window_Prompt() {
        InitializeComponent();
        DataContext = _viewModel;
        _transparencyComponent = new TransparencyComponent(this, null);
        Input.Focus();
    }

    /// <summary>
    /// A function that is executed before the handler of the okay button is executed.
    /// If this method returns false, the dialog box is not closed.
    /// An error message can be set using the <see cref="ErrorMessage"/> property.
    /// </summary>
    public Func<string, bool>? Validate { get; set; }

    public string Description
    {
        get => _viewModel.Description;
        set => _viewModel.Description = value;
    }

    public string Text
    {
        get => _viewModel.Text;
        set => _viewModel.Text = value;
    }

    public string ErrorMessage
    {
        get => _viewModel.ErrorMessage;
        set => _viewModel.ErrorMessage = value;
    }
    private void OkayButton_Click(object? sender, RoutedEventArgs e) {
        if (Validate?.Invoke(Text) != false)
            DialogResult = true;
    }

    private void CancelButton_Click(object? sender, RoutedEventArgs e) {
        DialogResult = false;
    }

    private void TextBox_PreviewKeyDown(object? sender, System.Windows.Input.KeyEventArgs e) {
        if (e.Key == System.Windows.Input.Key.Enter)
            OkayButton_Click(null, null);
    }

    public void Dispose()
    {
        _transparencyComponent.Dispose();
    }
}

[DoNotNotify]
internal sealed partial class PromptViewModel : ObservableObject
{
    [ObservableProperty]
    public partial string Description { get; set; } = "";

    [ObservableProperty]
    public partial string Text { get; set; } = "";

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = "";
}
/// <summary>
/// If the given string is empty, collapses the element.
/// </summary>
public class CollapseIfEmptyConverter : IValueConverter {
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        string.IsNullOrWhiteSpace(value?.ToString()) ? Visibility.Collapsed : Visibility.Visible;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotImplementedException();
}
