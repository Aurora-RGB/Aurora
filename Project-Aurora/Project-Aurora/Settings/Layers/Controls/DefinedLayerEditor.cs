using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using AuroraRgb.Controls;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Utils;
using Common.Devices;
using Xceed.Wpf.Toolkit;
using Brushes = System.Windows.Media.Brushes;
using KeySequenceControl = AuroraRgb.Controls.KeySequence;
using Profile = AuroraRgb.Profiles.Application;
using GradientEditor = ColorBox.Implementation.ColorBox;

namespace AuroraRgb.Settings.Layers.Controls;

internal sealed class DefinedLayerEditor : UserControl, IProfileContainingControl
{
    private const double FieldSpacing = 6;
    private const double ColumnSpacing = 12;

    private readonly List<GameStateParameterPicker> _variablePickers = [];
    private readonly List<IProfileContainingControl> _profileControls = [];
    private readonly List<OverrideMarker> _overrideMarkers = [];
    private readonly Func<string, FrameworkElement>? _createSection;
    private readonly LayerHandlerProperties _properties;
    private readonly Profile? _profile;
    private Layer? _layer;

    public DefinedLayerEditor(LayerEditorDefinition definition, LayerHandlerProperties properties,
        Profile? profile = null, Func<string, FrameworkElement>? createSection = null)
    {
        DataContext = properties;
        _properties = properties;
        Binding.AddSourceUpdatedHandler(this, (_, _) => properties.OnPropertiesChanged(this));
        _profile = profile;
        _createSection = createSection;
        var columns = new WrapPanel();
        foreach (var column in definition.Columns)
        {
            var content = CreateStack(column.Elements);
            content.Margin = new Thickness(0, 0, ColumnSpacing, 0);
            Grid.SetIsSharedSizeScope(content, true);
            columns.Children.Add(content);
        }
        Content = columns;
    }

    public void SetLayer(Layer? layer)
    {
        if (_layer != null)
            PropertyChangedEventManager.RemoveHandler(_layer, OverridesChanged, nameof(Layer.OverrideLogic));

        _layer = layer;
        if (layer != null)
            PropertyChangedEventManager.AddHandler(layer, OverridesChanged, nameof(Layer.OverrideLogic));

        UpdateOverrideMarkers();
    }

    private void OverridesChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (Dispatcher.CheckAccess())
            UpdateOverrideMarkers();
        else
            _ = Dispatcher.InvokeAsync(UpdateOverrideMarkers);
    }

    private void UpdateOverrideMarkers()
    {
        var overrides = _layer?.OverrideLogic?
            .Where(entry => entry.Value != null)
            .Select(entry => _properties.ResolveOverrideName(entry.Key))
            .ToHashSet(StringComparer.Ordinal);

        foreach (var marker in _overrideMarkers)
        {
            var overridden = overrides != null &&
                (overrides.Contains(_properties.ResolveOverrideName(marker.PropertyName)) ||
                 (marker.OverridePropertyName is { } name && overrides.Contains(_properties.ResolveOverrideName(name))));
            marker.Editor.IsEnabled = !overridden;
            marker.Editor.Opacity = overridden ? 0.65 : 1;
            marker.Stripes.Visibility = overridden ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    public void SetProfile(Profile profile)
    {
        foreach (var picker in _variablePickers)
            picker.Application = profile;
        foreach (var control in _profileControls)
            control.SetProfile(profile);
    }

    private StackPanel CreateStack(IEnumerable<LayerEditorElement> elements)
    {
        var stack = new StackPanel();
        foreach (var element in elements)
        {
            var control = element switch
            {
                LayerEditorField field => CreateField(field),
                LayerEditorText text => new TextBlock { Text = text.Text, TextWrapping = TextWrapping.Wrap, MaxWidth = 460 },
                LayerEditorLink link => CreateLink(link),
                LayerEditorCustomSection section => CreateSection(section.Id),
                LayerEditorKeySlots slots => new KeySlotsEditor(slots.SlotLabels)
                    .WithBinding(KeySlotsEditor.KeysProperty, new Binding(slots.PropertyPath) { Mode = BindingMode.OneWay }),
                LayerEditorPanel panel => new GroupBox
                {
                    Header = panel.Title,
                    Content = CreateStack(panel.Elements),
                    Padding = new Thickness(FieldSpacing)
                },
                _ => throw new ArgumentOutOfRangeException(nameof(elements), element, "Unknown layer editor element.")
            };
            if (element.EnabledWhen is { } enabled)
                BindCondition(control, IsEnabledProperty, enabled);
            control = element switch
            {
                LayerEditorField { CanvasOnly: false } field => AddOverrideMarker(control, field.PropertyPath, field.OverridePropertyName),
                LayerEditorKeySlots slots => AddOverrideMarker(control, slots.PropertyPath),
                _ => control
            };
            if (element.VisibleWhen is { } visibility)
                BindCondition(control, VisibilityProperty, visibility);
            control.Margin = new Thickness(0, 0, 0, FieldSpacing);
            stack.Children.Add(control);
        }
        return stack;
    }

    private Grid AddOverrideMarker(FrameworkElement control, string propertyPath, string? overridePropertyName = null)
    {
        // An override on the parent property also controls editors for its nested values.
        var separator = propertyPath.IndexOf('.');
        var propertyName = separator < 0 ? propertyPath : propertyPath[..separator];
        var editor = new Border { Child = control };
        var foreground = new Border { IsHitTestVisible = false };
        foreground.SetResourceReference(Border.BackgroundProperty, "LayerOverrideStripeBrush");
        var stripes = new Border
        {
            Background = Brushes.Transparent,
            Visibility = Visibility.Collapsed,
            ToolTip = "This setting is controlled by an override. Edit or remove it in the Overrides panel.",
            Child = foreground
        };
        ToolTipService.SetShowOnDisabled(stripes, true);
        _overrideMarkers.Add(new OverrideMarker(propertyName, overridePropertyName, editor, stripes));
        return new Grid { Children = { editor, stripes } };
    }

    private sealed record OverrideMarker(string PropertyName, string? OverridePropertyName, Border Editor, Border Stripes);

    private FrameworkElement CreateSection(string id)
    {
        var control = _createSection?.Invoke(id)
            ?? throw new InvalidOperationException($"No WPF editor is registered for '{id}'.");
        if (control is IProfileContainingControl profileControl)
            _profileControls.Add(profileControl);
        return control;
    }

    private static Button CreateLink(LayerEditorLink link)
    {
        var button = new Button { Content = link.Label, HorizontalAlignment = HorizontalAlignment.Left };
        button.Click += (_, _) => Process.Start(new ProcessStartInfo(link.Address.AbsoluteUri) { UseShellExecute = true });
        return button;
    }

    private FrameworkElement CreateField(LayerEditorField field)
    {
        var binding = new Binding(field.PropertyPath)
        {
            Mode = BindingMode.TwoWay,
            NotifyOnSourceUpdated = field.PropertyPath.Contains('.')
        };
        var type = Nullable.GetUnderlyingType(field.ValueType) ?? field.ValueType;
        if (type == typeof(bool))
            return new CheckBox { Content = field.Label, ToolTip = field.ToolTip }
                .WithBinding(CheckBox.IsCheckedProperty, binding);

        if (type == typeof(KeySequence))
        {
            var keys = new KeySequenceControl
            {
                Title = field.Label,
                RecordingTag = field.RecordingTag ?? field.PropertyPath,
                FreestyleEnabled = field.AllowFreeform,
                ShowOnCanvas = field.ShowOnCanvas,
                ToolTip = field.ToolTip
            }.WithBinding(KeySequenceControl.SequenceProperty, binding);
            return field.CanvasOnly
                ? new Canvas { ClipToBounds = true, Height = 0, IsHitTestVisible = false, Children = { keys } }
                : keys;
        }

        var editor = CreateValueEditor(type, binding, field);
        var label = new Label
        {
            Content = field.Label,
            Target = editor,
            VerticalAlignment = VerticalAlignment.Center,
            Padding = new Thickness(0),
            Margin = new Thickness(0, 0, FieldSpacing, 0)
        };
        var row = new Grid { ToolTip = field.ToolTip };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, SharedSizeGroup = "Label" });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(editor, 1);
        row.Children.Add(label);
        row.Children.Add(editor);
        return row;
    }

    private FrameworkElement CreateValueEditor(Type type, Binding binding, LayerEditorField field)
    {
        if (field.ImageFile)
            return CreateImagePicker(binding);

        if (type == typeof(Color))
            return new ColorPicker { ColorMode = ColorMode.ColorCanvas, UsingAlphaChannel = true, MinWidth = 140 }
                .WithBinding(ColorPicker.SelectedColorProperty, binding, converter: new OptionalColorConverter());

        if (type == typeof(Keybind[]))
            return new KeyBindList { MinWidth = 140 }.WithBinding(KeyBindList.KeybindsProperty, binding);

        if (type == typeof(VariablePath))
        {
            var picker = new GameStateParameterPicker { PropertyType = GSIPropertyType.Number, MinWidth = 160 };
            if (_profile != null)
                picker.Application = _profile;
            _variablePickers.Add(picker);
            return picker.WithBinding(GameStateParameterPicker.SelectedPathProperty, binding);
        }

        if (type.IsEnum || field.Choices != null)
        {
            var items = (field.Choices ?? EnumUtils.GetValues(type).Cast<object>())
                .Select(value => value is LayerEditorChoice choice ? choice : new LayerEditorChoice(((Enum)value).GetDescription(), value));
            return new ComboBox { ItemsSource = items, DisplayMemberPath = "Label", SelectedValuePath = "Value", MinWidth = 140 }
                .WithBinding(Selector.SelectedValueProperty, binding);
        }

        if (type == typeof(EffectBrush) || type == typeof(ColorStopCollection))
            return CreateGradientEditor(type, binding, field.GradientPresets);

        if (type == typeof(Dictionary<DeviceKeys, DeviceKeys>))
            return new KeyCloneEditor().WithBinding(KeyCloneEditor.ClonesProperty, binding, BindingMode.OneWay);

        var number = field.Number;
        if (number?.Slider == true)
            return CreateSlider(binding, number);

        if (number?.Scale is { } scale && scale != 1)
            binding.Converter = new NumberScaleConverter(scale);

        if (type == typeof(float) && number is { WholeNumbers: false })
        {
            var editor = new SingleUpDown
            {
                Minimum = (float?)number.Minimum,
                Maximum = (float?)number.Maximum,
                Increment = (float?)number.Step ?? 0.1f,
                MinWidth = 100
            }.WithBinding(SingleUpDown.ValueProperty, binding);
            BindNumberLimits(editor, SingleUpDown.MinimumProperty, SingleUpDown.MaximumProperty, number);
            return editor;
        }

        if (type == typeof(double) && number is { WholeNumbers: false })
        {
            var editor = new DoubleUpDown
            {
                Minimum = number.Minimum,
                Maximum = number.Maximum,
                Increment = number.Step ?? 0.1,
                MinWidth = 100
            }.WithBinding(DoubleUpDown.ValueProperty, binding);
            BindNumberLimits(editor, DoubleUpDown.MinimumProperty, DoubleUpDown.MaximumProperty, number);
            return editor;
        }

        if (number != null && (type == typeof(int) || number.WholeNumbers))
        {
            var editor = new IntegerUpDown
            {
                Minimum = (int?)number.Minimum,
                Maximum = (int?)number.Maximum,
                Increment = (int?)number.Step ?? 1,
                MinWidth = 100
            }.WithBinding(IntegerUpDown.ValueProperty, binding);
            BindNumberLimits(editor, IntegerUpDown.MinimumProperty, IntegerUpDown.MaximumProperty, number);
            return editor;
        }

        return new Control_FieldPresenter { Type = type, MinWidth = 100 }
            .WithBinding(Control_FieldPresenter.ValueProperty, binding);
    }

    private static void BindNumberLimits(FrameworkElement editor, DependencyProperty minimum,
        DependencyProperty maximum, LayerEditorNumber number)
    {
        if (number.MinimumPath is { } minimumPath)
            editor.SetBinding(minimum, new Binding(minimumPath) { Mode = BindingMode.OneWay });
        if (number.MaximumPath is { } maximumPath)
            editor.SetBinding(maximum, new Binding(maximumPath) { Mode = BindingMode.OneWay });
    }

    private static FrameworkElement CreateSlider(Binding binding, LayerEditorNumber number)
    {
        var slider = new Slider
        {
            Minimum = number.Minimum ?? 0,
            Maximum = number.Maximum ?? 100,
            TickFrequency = number.Step ?? 1,
            IsSnapToTickEnabled = number.Step.HasValue,
            MinWidth = 120
        }.WithBinding(RangeBase.ValueProperty, binding);
        var readout = new TextBlock { Margin = new Thickness(FieldSpacing, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        readout.SetBinding(TextBlock.TextProperty, new Binding(nameof(Slider.Value))
        {
            Source = slider,
            StringFormat = number.Format ?? "{0:0.##}"
        });
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        panel.Children.Add(slider);
        panel.Children.Add(readout);
        return panel;
    }

    private FrameworkElement CreateGradientEditor(Type type, Binding binding, bool presets)
    {
        binding.Converter = type == typeof(EffectBrush) ? new EffectMediaBrushConverter() : new ColorStopsConverter();
        binding.NotifyOnSourceUpdated = true;
        var editor = new GradientEditor { MinWidth = 235, Height = 80 }.WithBinding(ContentControl.ContentProperty, binding);
        if (!presets)
            return editor;

        var panel = new StackPanel();
        var buttons = new WrapPanel { Margin = new Thickness(0, FieldSpacing, 0, 0) };
        panel.Children.Add(editor);
        panel.Children.Add(buttons);
        AddPreset("Rainbow", ColorSpectrum.Rainbow);
        AddPreset("Seamless Rainbow", ColorSpectrum.RainbowLoop);
        return panel;

        void AddPreset(string label, ColorSpectrum spectrum)
        {
            var button = new Button { Content = label, Margin = new Thickness(0, 0, FieldSpacing, 0) };
            button.Click += (_, _) => editor.Brush = new EffectBrush(spectrum).ToMediaBrush();
            buttons.Children.Add(button);
        }
    }

    private static FrameworkElement CreateImagePicker(Binding binding)
    {
        var path = new TextBox { IsReadOnly = true, MinWidth = 150 }.WithBinding(TextBox.TextProperty, binding);
        var button = new Button { Content = "Select Image", Margin = new Thickness(FieldSpacing, 0, 0, 0) };
        button.Click += (_, _) =>
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Image files|*.jpg;*.jpeg;*.jpe;*.png;*.gif;*.bmp;*.tiff;*.tif",
                Title = "Please select an image."
            };
            if (dialog.ShowDialog() == true && File.Exists(dialog.FileName))
            {
                path.SetCurrentValue(TextBox.TextProperty, dialog.FileName);
                path.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            }
        };
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        panel.Children.Add(path);
        panel.Children.Add(button);
        return panel;
    }

    private static void BindCondition(FrameworkElement element, DependencyProperty property, LayerEditorCondition condition)
    {
        element.SetBinding(property, new Binding(condition.PropertyPath)
        {
            Mode = BindingMode.OneWay,
            Converter = new ConditionConverter(condition),
            FallbackValue = property == VisibilityProperty ? Visibility.Collapsed : false
        });
    }

    private sealed class ConditionConverter(LayerEditorCondition condition) : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var matches = condition.Values.Contains(value) != condition.Negate;
            if (targetType == typeof(Visibility))
                return matches ? Visibility.Visible : Visibility.Collapsed;
            return matches;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }

    private sealed class NumberScaleConverter(double scale) : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var scaled = System.Convert.ToDouble(value, culture) * scale;
            var type = Nullable.GetUnderlyingType(targetType) ?? targetType;
            return type == typeof(int) ? (object)(int)scaled : System.Convert.ChangeType(scaled, type, culture);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            value == null ? Binding.DoNothing : System.Convert.ChangeType(System.Convert.ToDouble(value, culture) / scale,
                Nullable.GetUnderlyingType(targetType) ?? targetType, culture);
    }

    private sealed class OptionalColorConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object parameter, CultureInfo culture) =>
            value is Color color ? color.ToMediaColor() : null;

        public object ConvertBack(object? value, Type targetType, object parameter, CultureInfo culture) =>
            value is System.Windows.Media.Color color ? color.ToDrawingColor() : Binding.DoNothing;
    }

    private sealed class ColorStopsConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            ((ColorStopCollection)value).ToMediaBrush();

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            value is System.Windows.Media.Brush brush ? brush.ToColorStops() : Binding.DoNothing;
    }
}
