/*****************   NCore Softwares Pvt. Ltd., India   **************************

   ColorBox

   Copyright (C) 2013 NCore Softwares Pvt. Ltd.

   This program is provided to you under the terms of the Microsoft Public
   License (Ms-PL) as published at http://colorbox.codeplex.com/license

***********************************************************************************/

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ColorBox.Utils;

namespace ColorBox.Implementation;

[TemplatePart(Name = PART_CurrentColor, Type = typeof(TextBox))]
public class ColorBox : Control
{
    internal const string PART_CurrentColor = "PART_CurrentColor";

    private bool _hsbSetInternally;
    private bool _rgbSetInternally;
    internal bool _BrushSetInternally;
    internal bool _BrushTypeSetInternally;
    internal bool _UpdateBrush = true;

    internal TextBox? CurrentColorTextBox
    {
        get;
        private set;
    }

    static ColorBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ColorBox), new FrameworkPropertyMetadata(typeof(ColorBox)));
    }

    public ColorBox()
    {
        CommandBindings.Add(new CommandBinding(RemoveGradientStop, RemoveGradientStop_Executed));
        CommandBindings.Add(new CommandBinding(ReverseGradientStop, ReverseGradientStop_Executed));
    }

    public static readonly RoutedCommand RemoveGradientStop = new();
    public static readonly RoutedCommand ReverseGradientStop = new();

    public override void OnApplyTemplate()
    {
        if (CurrentColorTextBox is { } previousTextBox)
            previousTextBox.PreviewKeyDown -= CurrentColorTextBox_PreviewKeyDown;

        base.OnApplyTemplate();

        CurrentColorTextBox = GetTemplateChild(PART_CurrentColor) as TextBox;
        if (CurrentColorTextBox != null)
        {
            CurrentColorTextBox.PreviewKeyDown += CurrentColorTextBox_PreviewKeyDown;
        }
    }

    private void CurrentColorTextBox_PreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && sender is TextBox textBox)
            textBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
    }
        
    private void RemoveGradientStop_Executed(object? sender, ExecutedRoutedEventArgs e)
    {
        if (Gradients is { Count: > 2 } gradients && SelectedGradient is { } selected)
        {
            gradients.Remove(selected);
            SetBrush();
        }
    }

    private void ReverseGradientStop_Executed(object? sender, ExecutedRoutedEventArgs e)
    {
        if (Gradients is not { } gradients) return;

        var wasUpdatingBrush = _UpdateBrush;
        var wasSettingBrushInternally = _BrushSetInternally;
        _UpdateBrush = false;
        _BrushSetInternally = true;
        try
        {
            foreach (var stop in gradients)
                stop.Offset = 1.0 - stop.Offset;
        }
        finally
        {
            _UpdateBrush = wasUpdatingBrush;
            _BrushSetInternally = wasSettingBrushInternally;
        }

        SetBrush();
    }

    #region Private Properties

    double StartX
    {
        get => (double)GetValue(StartXProperty);
        set => SetValue(StartXProperty, value);
    }
    static readonly DependencyProperty StartXProperty =
        DependencyProperty.Register(nameof(StartX), typeof(double), typeof(ColorBox), new PropertyMetadata(0.5, StartXChanged));
    private static void StartXChanged(DependencyObject property, DependencyPropertyChangedEventArgs args) =>
        UpdateGradient<LinearGradientBrush, double>(property, (double)args.NewValue,
            static (brush, value) => brush.StartPoint = new Point(value, brush.StartPoint.Y));

    double StartY
    {
        get => (double)GetValue(StartYProperty);
        set => SetValue(StartYProperty, value);
    }
    static readonly DependencyProperty StartYProperty =
        DependencyProperty.Register(nameof(StartY), typeof(double), typeof(ColorBox), new PropertyMetadata(0.0, StartYChanged));
    private static void StartYChanged(DependencyObject property, DependencyPropertyChangedEventArgs args) =>
        UpdateGradient<LinearGradientBrush, double>(property, (double)args.NewValue,
            static (brush, value) => brush.StartPoint = new Point(brush.StartPoint.X, value));

    double EndX
    {
        get => (double)GetValue(EndXProperty);
        set => SetValue(EndXProperty, value);
    }
    static readonly DependencyProperty EndXProperty =
        DependencyProperty.Register(nameof(EndX), typeof(double), typeof(ColorBox), new PropertyMetadata(0.5, EndXChanged));
    private static void EndXChanged(DependencyObject property, DependencyPropertyChangedEventArgs args) =>
        UpdateGradient<LinearGradientBrush, double>(property, (double)args.NewValue,
            static (brush, value) => brush.EndPoint = new Point(value, brush.EndPoint.Y));

    double EndY
    {
        get => (double)GetValue(EndYProperty);
        set => SetValue(EndYProperty, value);
    }
    static readonly DependencyProperty EndYProperty =
        DependencyProperty.Register(nameof(EndY), typeof(double), typeof(ColorBox), new PropertyMetadata(1.0, EndYChanged));
    private static void EndYChanged(DependencyObject property, DependencyPropertyChangedEventArgs args) =>
        UpdateGradient<LinearGradientBrush, double>(property, (double)args.NewValue,
            static (brush, value) => brush.EndPoint = new Point(brush.EndPoint.X, value));



    double GradientOriginX
    {
        get => (double)GetValue(GradientOriginXProperty);
        set => SetValue(GradientOriginXProperty, value);
    }
    static readonly DependencyProperty GradientOriginXProperty =
        DependencyProperty.Register(nameof(GradientOriginX), typeof(double), typeof(ColorBox), new PropertyMetadata(0.5, GradientOriginXChanged));
    private static void GradientOriginXChanged(DependencyObject property, DependencyPropertyChangedEventArgs args) =>
        UpdateGradient<RadialGradientBrush, double>(property, (double)args.NewValue,
            static (brush, value) => brush.GradientOrigin = new Point(value, brush.GradientOrigin.Y));

    double GradientOriginY
    {
        get => (double)GetValue(GradientOriginYProperty);
        set => SetValue(GradientOriginYProperty, value);
    }
    static readonly DependencyProperty GradientOriginYProperty =
        DependencyProperty.Register(nameof(GradientOriginY), typeof(double), typeof(ColorBox), new PropertyMetadata(0.5, GradientOriginYChanged));
    private static void GradientOriginYChanged(DependencyObject property, DependencyPropertyChangedEventArgs args) =>
        UpdateGradient<RadialGradientBrush, double>(property, (double)args.NewValue,
            static (brush, value) => brush.GradientOrigin = new Point(brush.GradientOrigin.X, value));

    double CenterX
    {
        get => (double)GetValue(CenterXProperty);
        set => SetValue(CenterXProperty, value);
    }
    static readonly DependencyProperty CenterXProperty =
        DependencyProperty.Register(nameof(CenterX), typeof(double), typeof(ColorBox), new PropertyMetadata(0.5, CenterXChanged));
    private static void CenterXChanged(DependencyObject property, DependencyPropertyChangedEventArgs args) =>
        UpdateGradient<RadialGradientBrush, double>(property, (double)args.NewValue,
            static (brush, value) => brush.Center = new Point(value, brush.Center.Y));

    double CenterY
    {
        get => (double)GetValue(CenterYProperty);
        set => SetValue(CenterYProperty, value);
    }
    static readonly DependencyProperty CenterYProperty =
        DependencyProperty.Register(nameof(CenterY), typeof(double), typeof(ColorBox), new PropertyMetadata(0.5, CenterYChanged));
    private static void CenterYChanged(DependencyObject property, DependencyPropertyChangedEventArgs args) =>
        UpdateGradient<RadialGradientBrush, double>(property, (double)args.NewValue,
            static (brush, value) => brush.Center = new Point(brush.Center.X, value));

    double RadiusX
    {
        get => (double)GetValue(RadiusXProperty);
        set => SetValue(RadiusXProperty, value);
    }
    static readonly DependencyProperty RadiusXProperty =
        DependencyProperty.Register(nameof(RadiusX), typeof(double), typeof(ColorBox), new PropertyMetadata(0.5, RadiusXChanged));
    private static void RadiusXChanged(DependencyObject property, DependencyPropertyChangedEventArgs args) =>
        UpdateGradient<RadialGradientBrush, double>(property, (double)args.NewValue,
            static (brush, value) => brush.RadiusX = value);

    double RadiusY
    {
        get => (double)GetValue(RadiusYProperty);
        set => SetValue(RadiusYProperty, value);
    }
    static readonly DependencyProperty RadiusYProperty =
        DependencyProperty.Register(nameof(RadiusY), typeof(double), typeof(ColorBox), new PropertyMetadata(0.5, RadiusYChanged));
    private static void RadiusYChanged(DependencyObject property, DependencyPropertyChangedEventArgs args) =>
        UpdateGradient<RadialGradientBrush, double>(property, (double)args.NewValue,
            static (brush, value) => brush.RadiusY = value);

    double BrushOpacity
    {
        get => (double)GetValue(BrushOpacityProperty);
        set => SetValue(BrushOpacityProperty, value);
    }
    static readonly DependencyProperty BrushOpacityProperty =
        DependencyProperty.Register(nameof(BrushOpacity), typeof(double), typeof(ColorBox), new PropertyMetadata(1.0));
    //static void BrushOpacityChanged(DependencyObject property, DependencyPropertyChangedEventArgs args)
    //{
    //    ColorBox cp = property as ColorBox;
    //    cp._BrushSetInternally = true;
    //    cp.Brush.Opacity = (double)args.NewValue;
    //    cp._BrushSetInternally = false;            
    //}

    GradientSpreadMethod SpreadMethod
    {
        get => (GradientSpreadMethod)GetValue(SpreadMethodProperty);
        set => SetValue(SpreadMethodProperty, value);
    }
    static readonly DependencyProperty SpreadMethodProperty =
        DependencyProperty.Register(nameof(SpreadMethod), typeof(GradientSpreadMethod), typeof(ColorBox), new PropertyMetadata(GradientSpreadMethod.Pad, SpreadMethodChanged));
    private static void SpreadMethodChanged(DependencyObject property, DependencyPropertyChangedEventArgs args) =>
        UpdateGradient<GradientBrush, GradientSpreadMethod>(property, (GradientSpreadMethod)args.NewValue,
            static (brush, value) => brush.SpreadMethod = value);

    BrushMappingMode MappingMode
    {
        get => (BrushMappingMode)GetValue(MappingModeProperty);
        set => SetValue(MappingModeProperty, value);
    }
    static readonly DependencyProperty MappingModeProperty =
        DependencyProperty.Register(nameof(MappingMode), typeof(BrushMappingMode), typeof(ColorBox), new PropertyMetadata(BrushMappingMode.RelativeToBoundingBox, MappingModeChanged));
    private static void MappingModeChanged(DependencyObject property, DependencyPropertyChangedEventArgs args) =>
        UpdateGradient<GradientBrush, BrushMappingMode>(property, (BrushMappingMode)args.NewValue,
            static (brush, value) => brush.MappingMode = value);

    private static void UpdateGradient<TBrush, TValue>(DependencyObject source, TValue value, Action<TBrush, TValue> update)
        where TBrush : GradientBrush
    {
        if (source is not ColorBox { _BrushTypeSetInternally: false, Brush: TBrush brush } colorBox) return;

        var wasSettingBrushInternally = colorBox._BrushSetInternally;
        colorBox._BrushSetInternally = true;
        try
        {
            update(brush, value);
        }
        finally
        {
            colorBox._BrushSetInternally = wasSettingBrushInternally;
        }
    }

    #endregion

    #region Internal Properties

    internal ObservableCollection<GradientStop>? Gradients
    {
        get => (ObservableCollection<GradientStop>?)GetValue(GradientsProperty);
        set => SetValue(GradientsProperty, value);
    }
    internal static readonly DependencyProperty GradientsProperty =
        DependencyProperty.Register(nameof(Gradients), typeof(ObservableCollection<GradientStop>), typeof(ColorBox));

    internal GradientStop? SelectedGradient
    {
        get => (GradientStop?)GetValue(SelectedGradientProperty);
        set => SetValue(SelectedGradientProperty, value);
    }
    internal static readonly DependencyProperty SelectedGradientProperty =
        DependencyProperty.Register(nameof(SelectedGradient), typeof(GradientStop), typeof(ColorBox));

    internal BrushTypes BrushType
    {
        get => (BrushTypes)GetValue(BrushTypeProperty);
        set => SetValue(BrushTypeProperty, value);
    }
    internal static readonly DependencyProperty BrushTypeProperty =
        DependencyProperty.Register(nameof(BrushType), typeof(BrushTypes), typeof(ColorBox),
            new FrameworkPropertyMetadata(BrushTypes.Solid, BrushTypeChanged));
    private static void BrushTypeChanged(DependencyObject property, DependencyPropertyChangedEventArgs args)
    {
        if (property is not ColorBox { _BrushTypeSetInternally: false } colorBox) return;

        colorBox.EnsureGradients();
        colorBox.SetBrush();
    }

    private ObservableCollection<GradientStop> EnsureGradients()
    {
        return Gradients ??= new ObservableCollection<GradientStop>
        {
            new(Colors.Black, 0),
            new(Colors.White, 1)
        };
    }
        
    #endregion

    #region Public Properties

    public IEnumerable<Enum> SpreadMethodTypes
    {
        get
        {
            var temp = GradientSpreadMethod.Pad | GradientSpreadMethod.Reflect | GradientSpreadMethod.Repeat;
            foreach (Enum value in Enum.GetValues(temp.GetType()))
                if (temp.HasFlag(value))
                    yield return value;
        }
    }

    public IEnumerable<Enum> MappingModeTypes
    {
        get
        {
            var temp = BrushMappingMode.Absolute | BrushMappingMode.RelativeToBoundingBox;
            foreach (Enum value in Enum.GetValues(temp.GetType()))
                if (temp.HasFlag(value))
                    yield return value;
        }
    }

    public IEnumerable<Enum> AvailableBrushTypes
    {
        get
        {
            var temp = /*BrushTypes.None |*/ BrushTypes.Solid | BrushTypes.Linear | BrushTypes.Radial;
            foreach (Enum value in Enum.GetValues(temp.GetType()))
                if (temp.HasFlag(value))
                    yield return value;
        }
    }

    public Brush? Brush
    {
        get => (Brush?)GetValue(BrushProperty);
        set => SetValue(BrushProperty, value);
    }
    public static readonly DependencyProperty BrushProperty =
        DependencyProperty.Register(nameof(Brush), typeof(Brush), typeof(ColorBox)
            , new FrameworkPropertyMetadata(null, BrushChangedInternal));
    private static void BrushChangedInternal(DependencyObject property, DependencyPropertyChangedEventArgs args)
    {
        if (property is not ColorBox colorBox) return;

        var brush = (Brush?)args.NewValue;
        if (colorBox._BrushSetInternally)
        {
            colorBox.RaiseBrushChangedEvent(brush);
            return;
        }

        var wasSettingBrushTypeInternally = colorBox._BrushTypeSetInternally;
        colorBox._BrushTypeSetInternally = true;
        try
        {
            switch (brush)
            {
                case null:
                    colorBox.BrushType = BrushTypes.Solid;
                    colorBox.Color = Colors.Red;
                    break;
                case SolidColorBrush solid:
                    colorBox.BrushType = BrushTypes.Solid;
                    colorBox.Color = solid.Color;
                    break;
                case LinearGradientBrush linear:
                    colorBox.StartX = linear.StartPoint.X;
                    colorBox.StartY = linear.StartPoint.Y;
                    colorBox.EndX = linear.EndPoint.X;
                    colorBox.EndY = linear.EndPoint.Y;
                    colorBox.MappingMode = linear.MappingMode;
                    colorBox.SpreadMethod = linear.SpreadMethod;
                    colorBox.Gradients = new ObservableCollection<GradientStop>(linear.GradientStops);
                    colorBox.BrushType = BrushTypes.Linear;
                    break;
                case RadialGradientBrush radial:
                    colorBox.GradientOriginX = radial.GradientOrigin.X;
                    colorBox.GradientOriginY = radial.GradientOrigin.Y;
                    colorBox.RadiusX = radial.RadiusX;
                    colorBox.RadiusY = radial.RadiusY;
                    colorBox.CenterX = radial.Center.X;
                    colorBox.CenterY = radial.Center.Y;
                    colorBox.MappingMode = radial.MappingMode;
                    colorBox.SpreadMethod = radial.SpreadMethod;
                    colorBox.Gradients = new ObservableCollection<GradientStop>(radial.GradientStops);
                    colorBox.BrushType = BrushTypes.Radial;
                    break;
            }
        }
        finally
        {
            colorBox._BrushTypeSetInternally = wasSettingBrushTypeInternally;
        }
    }

    public Color Color
    {
        get => (Color)GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }
    public static readonly DependencyProperty ColorProperty =
        DependencyProperty.Register(nameof(Color), typeof(Color), typeof(ColorBox), new UIPropertyMetadata(Colors.Black, OnColorChanged));

    public static void OnColorChanged(DependencyObject o, DependencyPropertyChangedEventArgs e)
    {
        if (o is not ColorBox colorBox || e.NewValue is not Color color) return;

        if (!colorBox._hsbSetInternally)
        {
            double hue = 0;
            double saturation = 0;
            double brightness = 0;
            ColorHelper.HsbFromColor(color, ref hue, ref saturation, ref brightness);

            colorBox._hsbSetInternally = true;
            try
            {
                colorBox.Alpha = color.A / 255d;
                colorBox.Hue = hue;
                colorBox.Saturation = saturation;
                colorBox.Brightness = brightness;
            }
            finally
            {
                colorBox._hsbSetInternally = false;
            }
        }

        if (!colorBox._rgbSetInternally)
        {
            colorBox._rgbSetInternally = true;
            try
            {
                colorBox.A = color.A;
                colorBox.R = color.R;
                colorBox.G = color.G;
                colorBox.B = color.B;
            }
            finally
            {
                colorBox._rgbSetInternally = false;
            }
        }

        if (colorBox is { _BrushTypeSetInternally: false, SelectedGradient: { } selected })
            selected.Color = color;

        colorBox.SetBrush();
        colorBox.RaiseColorChangedEvent(color);
    }

    #endregion

        
    #region Color Specific Properties

    private double Hue
    {
        get => (double)GetValue(HueProperty);
        set => SetValue(HueProperty, value);
    }
    private static readonly DependencyProperty HueProperty =
        DependencyProperty.Register(nameof(Hue), typeof(double), typeof(ColorBox),
            new FrameworkPropertyMetadata(1.0, UpdateColorHsb, HueCoerce));
    private static object HueCoerce(DependencyObject d, object hue)
    {
        var v = (double)hue;
        if (v < 0) return 0.0;
        if (v > 1) return 1.0;
        return v;
    }


    private double Brightness
    {
        get => (double)GetValue(BrightnessProperty);
        set => SetValue(BrightnessProperty, value);
    }
    private static readonly DependencyProperty BrightnessProperty =
        DependencyProperty.Register(nameof(Brightness), typeof(double), typeof(ColorBox),
            new FrameworkPropertyMetadata(0.0, UpdateColorHsb, BrightnessCoerce));
    private static object BrightnessCoerce(DependencyObject d, object brightness)
    {
        var v = (double)brightness;
        if (v < 0) return 0.0;
        if (v > 1) return 1.0;
        return v;
    }


    private double Saturation
    {
        get => (double)GetValue(SaturationProperty);
        set => SetValue(SaturationProperty, value);
    }
    private static readonly DependencyProperty SaturationProperty =
        DependencyProperty.Register(nameof(Saturation), typeof(double), typeof(ColorBox),
            new FrameworkPropertyMetadata(0.0, UpdateColorHsb, SaturationCoerce));
    private static object SaturationCoerce(DependencyObject d, object saturation)
    {
        var v = (double)saturation;
        if (v < 0) return 0.0;
        if (v > 1) return 1.0;
        return v;
    }


    private double Alpha
    {
        get => (double)GetValue(AlphaProperty);
        set => SetValue(AlphaProperty, value);
    }
    private static readonly DependencyProperty AlphaProperty =
        DependencyProperty.Register(nameof(Alpha), typeof(double), typeof(ColorBox),
            new FrameworkPropertyMetadata(1.0, UpdateColorHsb, AlphaCoerce));
    private static object AlphaCoerce(DependencyObject d, object alpha)
    {
        var v = (double)alpha;
        if (v < 0) return 0.0;
        if (v > 1) return 1.0;
        return v;
    }


    private int A
    {
        get => (int)GetValue(AProperty);
        set => SetValue(AProperty, value);
    }
    private static readonly DependencyProperty AProperty =
        DependencyProperty.Register(nameof(A), typeof(int), typeof(ColorBox),
            new FrameworkPropertyMetadata(255, UpdateColorRgb, RgbCoerce));


    private int R
    {
        get => (int)GetValue(RProperty);
        set => SetValue(RProperty, value);
    }
    private static readonly DependencyProperty RProperty =
        DependencyProperty.Register(nameof(R), typeof(int), typeof(ColorBox),
            new FrameworkPropertyMetadata(default(int), UpdateColorRgb, RgbCoerce));


    private int G
    {
        get => (int)GetValue(GProperty);
        set => SetValue(GProperty, value);
    }
    private static readonly DependencyProperty GProperty =
        DependencyProperty.Register(nameof(G), typeof(int), typeof(ColorBox),
            new FrameworkPropertyMetadata(default(int), UpdateColorRgb, RgbCoerce));


    private int B
    {
        get => (int)GetValue(BProperty);
        set => SetValue(BProperty, value);
    }
    private static readonly DependencyProperty BProperty =
        DependencyProperty.Register(nameof(B), typeof(int), typeof(ColorBox),
            new FrameworkPropertyMetadata(default(int), UpdateColorRgb, RgbCoerce));
        

    private static object RgbCoerce(DependencyObject d, object value)
    {
        var v = (int)value;
        if (v < 0) return 0;
        if (v > 255) return 255;
        return v;
    }

    #endregion

    /// <summary>
    /// Shared property changed callback to update the Color property
    /// </summary>
    public static void UpdateColorHsb(object o, DependencyPropertyChangedEventArgs e)
    {
        if (o is not ColorBox { _hsbSetInternally: false } colorBox) return;

        colorBox._hsbSetInternally = true;
        try
        {
            colorBox.Color = ColorHelper.ColorFromAhsb(colorBox.Alpha, colorBox.Hue, colorBox.Saturation, colorBox.Brightness);
        }
        finally
        {
            colorBox._hsbSetInternally = false;
        }
    }

    /// <summary>
    /// Shared property changed callback to update the Color property
    /// </summary>
    public static void UpdateColorRgb(object o, DependencyPropertyChangedEventArgs e)
    {
        if (o is not ColorBox { _rgbSetInternally: false } colorBox) return;

        colorBox._rgbSetInternally = true;
        try
        {
            colorBox.Color = Color.FromArgb((byte)colorBox.A, (byte)colorBox.R, (byte)colorBox.G, (byte)colorBox.B);
        }
        finally
        {
            colorBox._rgbSetInternally = false;
        }
    }

       
    #region ColorChanged Event

    public delegate void ColorChangedEventHandler(object? sender, ColorChangedEventArgs e);

    public static readonly RoutedEvent ColorChangedEvent =
        EventManager.RegisterRoutedEvent("ColorChanged", RoutingStrategy.Bubble, typeof(ColorChangedEventHandler), typeof(ColorBox));

    public event ColorChangedEventHandler? ColorChanged
    {
        add { if (value is not null) AddHandler(ColorChangedEvent, value); }
        remove { if (value is not null) RemoveHandler(ColorChangedEvent, value); }
    }

    void RaiseColorChangedEvent(Color color)
    {
        var newEventArgs = new ColorChangedEventArgs(ColorChangedEvent, color);
        RaiseEvent(newEventArgs);
    }

    #endregion

        
    #region BrushChanged Event

    public delegate void BrushChangedEventHandler(object? sender, BrushChangedEventArgs e);

    public static readonly RoutedEvent BrushChangedEvent =
        EventManager.RegisterRoutedEvent("BrushChanged", RoutingStrategy.Bubble, typeof(BrushChangedEventHandler), typeof(ColorBox));

    public event BrushChangedEventHandler? BrushChanged
    {
        add { if (value is not null) AddHandler(BrushChangedEvent, value); }
        remove { if (value is not null) RemoveHandler(BrushChangedEvent, value); }
    }

    private void RaiseBrushChangedEvent(Brush? brush)
    {
        var newEventArgs = new BrushChangedEventArgs(BrushChangedEvent, brush);
        RaiseEvent(newEventArgs);
    }

    #endregion
        

    internal void SetBrush()
    {
        if (!_UpdateBrush || _BrushTypeSetInternally) return;

        Brush? brush = BrushType switch
        {
            BrushTypes.Solid => new SolidColorBrush(Color),
            BrushTypes.Linear => new LinearGradientBrush(CopyGradientStops(), new Point(StartX, StartY), new Point(EndX, EndY))
            {
                MappingMode = MappingMode,
                SpreadMethod = SpreadMethod
            },
            BrushTypes.Radial => new RadialGradientBrush(CopyGradientStops())
            {
                GradientOrigin = new Point(GradientOriginX, GradientOriginY),
                Center = new Point(CenterX, CenterY),
                RadiusX = RadiusX,
                RadiusY = RadiusY,
                MappingMode = MappingMode,
                SpreadMethod = SpreadMethod
            },
            _ => null
        };

        if (brush is null) return;

        var wasSettingBrushInternally = _BrushSetInternally;
        _BrushSetInternally = true;
        try
        {
            SetCurrentValue(BrushProperty, brush);
        }
        finally
        {
            _BrushSetInternally = wasSettingBrushInternally;
        }
    }

    private GradientStopCollection CopyGradientStops()
    {
        var stops = new GradientStopCollection();
        foreach (var stop in EnsureGradients())
            stops.Add(new GradientStop(stop.Color, stop.Offset));

        return stops;
    }
}
