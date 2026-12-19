/*****************   NCore Softwares Pvt. Ltd., India   **************************

   ColorBox

   Copyright (C) 2013 NCore Softwares Pvt. Ltd.

   This program is provided to you under the terms of the Microsoft Public
   License (Ms-PL) as published at http://colorbox.codeplex.com/license

***********************************************************************************/

using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ColorBox.Implementation;

[TemplatePart(Name = PartTextBox, Type = typeof(TextBox))]
internal sealed class DoubleUpDown : ContentControl
{
    private const string PartTextBox = "PART_TextBox";
    private const double Increment = 0.1;
    private TextBox? _textBox;
    private bool _updatingText;

    static DoubleUpDown()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DoubleUpDown), new FrameworkPropertyMetadata(typeof(DoubleUpDown)));
    }

    private double? Value => Content as double?;

    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);
        UpdateText();
    }

    public override void OnApplyTemplate()
    {
        if (_textBox != null)
        {
            _textBox.TextChanged -= TextChanged;
            _textBox.LostFocus -= TextBoxLostFocus;
        }

        base.OnApplyTemplate();
        _textBox = GetTemplateChild(PartTextBox) as TextBox;
        if (_textBox != null)
        {
            UpdateText();
            _textBox.TextChanged += TextChanged;
            _textBox.LostFocus += TextBoxLostFocus;
        }
    }

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        _textBox?.Focus();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        switch (e.Key)
        {
            case Key.Up:
                Spin(Increment);
                e.Handled = true;
                break;
            case Key.Down:
                Spin(-Increment);
                e.Handled = true;
                break;
            case Key.Enter:
                UpdateText();
                break;
        }
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!e.Handled && e.Delta != 0 && _textBox is { IsFocused: true })
        {
            Spin(e.Delta > 0 ? Increment : -Increment);
            e.Handled = true;
        }
    }

    private void Spin(double delta)
    {
        SetCurrentValue(ContentProperty, Value is { } value ? value + delta : 0d);
        UpdateText();
    }

    private void TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_updatingText || sender is not TextBox textBox || textBox.Text == FormatValue())
            return;

        if (string.IsNullOrEmpty(textBox.Text))
        {
            SetValueFromText(0d);
        }
        else if (double.TryParse(textBox.Text, NumberStyles.Any, CultureInfo.CurrentCulture, out var value) && double.IsFinite(value))
        {
            SetValueFromText(value);
        }
    }

    private void SetValueFromText(double value)
    {
        _updatingText = true;
        try
        {
            SetCurrentValue(ContentProperty, value);
        }
        finally
        {
            _updatingText = false;
        }
    }

    private void TextBoxLostFocus(object? sender, RoutedEventArgs e) => UpdateText();

    private string FormatValue() => (Value ?? 0).ToString("F1", CultureInfo.CurrentCulture);

    private void UpdateText()
    {
        if (_updatingText || _textBox == null)
            return;

        _updatingText = true;
        try
        {
            _textBox.Text = FormatValue();
        }
        finally
        {
            _updatingText = false;
        }
    }
}
