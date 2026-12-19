/*****************   NCore Softwares Pvt. Ltd., India   **************************

   ColorBox

   Copyright (C) 2013 NCore Softwares Pvt. Ltd.

   This program is provided to you under the terms of the Microsoft Public
   License (Ms-PL) as published at http://colorbox.codeplex.com/license

***********************************************************************************/

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ColorBox.Editing;
using ColorBox.Utils;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ColorBox.Implementation;

[TemplatePart(Name = PartCurrentColor, Type = typeof(TextBox))]
[INotifyPropertyChanged(IncludeAdditionalHelperMethods = false)]
public partial class ColorBox : ContentControl
{
    private const string PartCurrentColor = "PART_CurrentColor";
    private TextBox? _currentColorTextBox;
    private bool _readingBrush;
    private bool _publishingBrush;

    public BrushEditor Editor { get; } = new();

    static ColorBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ColorBox), new FrameworkPropertyMetadata(typeof(ColorBox)));
    }

    public ColorBox()
    {
        Editor.PropertyChanged += EditorPropertyChanged;
        Editor.BrushEdited += (_, _) =>
        {
            if (!_readingBrush)
                PublishBrush();
        };
        CommandBindings.Add(new CommandBinding(RemoveGradientStop, (_, _) => Editor.RemoveSelectedStop()));
        CommandBindings.Add(new CommandBinding(ReverseGradientStop, (_, _) => Editor.ReverseStops()));
    }

    public static readonly RoutedCommand RemoveGradientStop = new();
    public static readonly RoutedCommand ReverseGradientStop = new();

    public IEnumerable<Enum> AvailableBrushTypes => BrushKindFactory.GetValues().Cast<Enum>();
    public IEnumerable<Enum> SpreadMethodTypes => GradientSpreadFactory.GetValues().Cast<Enum>();
    public IEnumerable<Enum> MappingModeTypes => GradientMappingFactory.GetValues().Cast<Enum>();

    public Brush? Brush
    {
        get => Content as Brush;
        set => SetCurrentValue(ContentProperty, value);
    }

    public Color Color
    {
        get => Editor.Color.ToMediaColor();
        set => Editor.Color = value.ToDrawingColor();
    }

    public delegate void ColorChangedEventHandler(object? sender, ColorChangedEventArgs e);
    public delegate void BrushChangedEventHandler(object? sender, BrushChangedEventArgs e);

    public static readonly RoutedEvent ColorChangedEvent =
        EventManager.RegisterRoutedEvent(nameof(ColorChanged), RoutingStrategy.Bubble, typeof(ColorChangedEventHandler), typeof(ColorBox));

    public static readonly RoutedEvent BrushChangedEvent =
        EventManager.RegisterRoutedEvent(nameof(BrushChanged), RoutingStrategy.Bubble, typeof(BrushChangedEventHandler), typeof(ColorBox));

    public event ColorChangedEventHandler? ColorChanged
    {
        add { if (value is not null) AddHandler(ColorChangedEvent, value); }
        remove { if (value is not null) RemoveHandler(ColorChangedEvent, value); }
    }

    public event BrushChangedEventHandler? BrushChanged
    {
        add { if (value is not null) AddHandler(BrushChangedEvent, value); }
        remove { if (value is not null) RemoveHandler(BrushChangedEvent, value); }
    }

    public override void OnApplyTemplate()
    {
        if (_currentColorTextBox != null)
            _currentColorTextBox.PreviewKeyDown -= CurrentColorTextBox_PreviewKeyDown;

        base.OnApplyTemplate();
        _currentColorTextBox = GetTemplateChild(PartCurrentColor) as TextBox;
        if (_currentColorTextBox != null)
            _currentColorTextBox.PreviewKeyDown += CurrentColorTextBox_PreviewKeyDown;
    }

    private static void CurrentColorTextBox_PreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && sender is TextBox textBox)
            textBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
    }

    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);
        var brush = newContent as Brush;
        if (_publishingBrush)
            RaiseEvent(new BrushChangedEventArgs(BrushChangedEvent, brush));
        else
            ReadBrush(brush);

        OnPropertyChanged(nameof(Brush));
    }

    private void ReadBrush(Brush? brush)
    {
        var previousColor = Color;
        _readingBrush = true;
        try
        {
            Editor.Opacity = brush?.Opacity ?? 1;
            switch (brush)
            {
                case null:
                    Editor.Kind = BrushKind.Solid;
                    Editor.Color = Colors.Red.ToDrawingColor();
                    break;
                case SolidColorBrush solid:
                    Editor.Kind = BrushKind.Solid;
                    Editor.Color = solid.Color.ToDrawingColor();
                    break;
                case LinearGradientBrush linear:
                    Editor.Kind = BrushKind.Linear;
                    Editor.StartX = linear.StartPoint.X;
                    Editor.StartY = linear.StartPoint.Y;
                    Editor.EndX = linear.EndPoint.X;
                    Editor.EndY = linear.EndPoint.Y;
                    ReadGradient(linear);
                    break;
                case RadialGradientBrush radial:
                    Editor.Kind = BrushKind.Radial;
                    Editor.OriginX = radial.GradientOrigin.X;
                    Editor.OriginY = radial.GradientOrigin.Y;
                    Editor.CenterX = radial.Center.X;
                    Editor.CenterY = radial.Center.Y;
                    Editor.RadiusX = radial.RadiusX;
                    Editor.RadiusY = radial.RadiusY;
                    ReadGradient(radial);
                    break;
            }
        }
        finally
        {
            _readingBrush = false;
        }

        if (Color != previousColor)
            NotifyColorChanged();
    }

    private void ReadGradient(GradientBrush gradient)
    {
        Editor.Mapping = (GradientMapping)gradient.MappingMode;
        Editor.Spread = (GradientSpread)gradient.SpreadMethod;
        Editor.LoadStops(gradient.GradientStops.Select(stop => new EditorGradientStop(stop.Color.ToDrawingColor(), stop.Offset)));
    }

    private void EditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!_readingBrush && e.PropertyName == nameof(BrushEditor.Color))
            NotifyColorChanged();
    }

    private void NotifyColorChanged()
    {
        OnPropertyChanged(nameof(Color));
        RaiseEvent(new ColorChangedEventArgs(ColorChangedEvent, Color));
    }

    private void PublishBrush()
    {
        Brush brush;
        switch (Editor.Kind)
        {
            case BrushKind.Linear:
                var linear = (Brush as LinearGradientBrush)?.CloneCurrentValue() ?? new LinearGradientBrush();
                linear.StartPoint = new Point(Editor.StartX, Editor.StartY);
                linear.EndPoint = new Point(Editor.EndX, Editor.EndY);
                WriteGradient(linear);
                brush = linear;
                break;
            case BrushKind.Radial:
                var radial = (Brush as RadialGradientBrush)?.CloneCurrentValue() ?? new RadialGradientBrush();
                radial.GradientOrigin = new Point(Editor.OriginX, Editor.OriginY);
                radial.Center = new Point(Editor.CenterX, Editor.CenterY);
                radial.RadiusX = Editor.RadiusX;
                radial.RadiusY = Editor.RadiusY;
                WriteGradient(radial);
                brush = radial;
                break;
            default:
                var solid = (Brush as SolidColorBrush)?.CloneCurrentValue() ?? new SolidColorBrush();
                solid.Color = Editor.Color.ToMediaColor();
                brush = solid;
                break;
        }

        brush.Opacity = Editor.Opacity;
        _publishingBrush = true;
        try
        {
            Brush = brush;
        }
        finally
        {
            _publishingBrush = false;
        }
    }

    private void WriteGradient(GradientBrush gradient)
    {
        gradient.MappingMode = (BrushMappingMode)Editor.Mapping;
        gradient.SpreadMethod = (GradientSpreadMethod)Editor.Spread;
        gradient.GradientStops = new GradientStopCollection(
            Editor.GradientStops.Select(stop => new GradientStop(stop.Color.ToMediaColor(), stop.Offset)));
    }
}
