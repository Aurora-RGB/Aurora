using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.CompilerServices;
using ColorBox.Utils;
using CommunityToolkit.Mvvm.ComponentModel;
using Raiqub.Generators.EnumUtilities;

namespace ColorBox.Editing;

[EnumGenerator]
public enum BrushKind { Solid, Linear, Radial }

[EnumGenerator]
public enum GradientMapping { Absolute, RelativeToBoundingBox }

[EnumGenerator]
public enum GradientSpread { Pad, Reflect, Repeat }

public sealed partial class BrushEditor : ObservableObject
{
    private readonly ObservableCollection<EditorGradientStop> _stops = [];
    private bool _updatingStops;
    private Color _color = Color.Black;
    private double _hue, _saturation, _brightness;
    private double _alpha = 1;

    public BrushEditor()
    {
        GradientStops = new ReadOnlyObservableCollection<EditorGradientStop>(_stops);
    }

    public event EventHandler? BrushEdited;

    public ReadOnlyObservableCollection<EditorGradientStop> GradientStops { get; }

    [ObservableProperty]
    public partial BrushKind Kind { get; set; }

    public EditorGradientStop? SelectedStop
    {
        get;
        set
        {
            if (value != null && !_stops.Contains(value) || !SetProperty(ref field, value))
                return;

            if (value != null && Kind != BrushKind.Solid)
                SetColor(value.Color, editStop: false);
        }
    }

    [ObservableProperty]
    public partial GradientMapping Mapping { get; set; } = GradientMapping.RelativeToBoundingBox;

    [ObservableProperty]
    public partial GradientSpread Spread { get; set; }

    [ObservableProperty]
    public partial double StartX { get; set; } = 0.5;

    [ObservableProperty]
    public partial double StartY { get; set; }

    [ObservableProperty]
    public partial double EndX { get; set; } = 0.5;

    [ObservableProperty]
    public partial double EndY { get; set; } = 1;

    [ObservableProperty]
    public partial double OriginX { get; set; } = 0.5;

    [ObservableProperty]
    public partial double OriginY { get; set; } = 0.5;

    [ObservableProperty]
    public partial double CenterX { get; set; } = 0.5;

    [ObservableProperty]
    public partial double CenterY { get; set; } = 0.5;

    [ObservableProperty]
    public partial double RadiusX { get; set; } = 0.5;

    [ObservableProperty]
    public partial double RadiusY { get; set; } = 0.5;

    public double Opacity
    {
        get;
        set
        {
            if (SetProperty(ref field, Math.Clamp(value, 0, 1)))
                OnBrushEdited();
        }
    } = 1;

    public Color Color
    {
        get => _color;
        set => SetColor(value, editStop: true);
    }

    public double Hue { get => _hue; set => SetHsb(ref _hue, value); }
    public double Saturation { get => _saturation; set => SetHsb(ref _saturation, value); }
    public double Brightness { get => _brightness; set => SetHsb(ref _brightness, value); }
    public double Alpha { get => _alpha; set => SetHsb(ref _alpha, value); }

    partial void OnKindChanged(BrushKind value)
    {
        if (value != BrushKind.Solid)
        {
            if (_stops.Count == 0)
            {
                AddStop(new EditorGradientStop(Color.Black, 0));
                AddStop(new EditorGradientStop(Color.White, 1));
            }

            SelectedStop ??= _stops[0];
            SetColor(SelectedStop.Color, editStop: false);
        }

        OnBrushEdited();
    }

    partial void OnMappingChanged(GradientMapping value) => OnBrushEdited();
    partial void OnSpreadChanged(GradientSpread value) => OnBrushEdited();
    partial void OnStartXChanged(double value) => OnBrushEdited();
    partial void OnStartYChanged(double value) => OnBrushEdited();
    partial void OnEndXChanged(double value) => OnBrushEdited();
    partial void OnEndYChanged(double value) => OnBrushEdited();
    partial void OnOriginXChanged(double value) => OnBrushEdited();
    partial void OnOriginYChanged(double value) => OnBrushEdited();
    partial void OnCenterXChanged(double value) => OnBrushEdited();
    partial void OnCenterYChanged(double value) => OnBrushEdited();
    partial void OnRadiusXChanged(double value) => OnBrushEdited();
    partial void OnRadiusYChanged(double value) => OnBrushEdited();

    internal void LoadStops(IEnumerable<EditorGradientStop> stops)
    {
        SelectedStop = null;
        foreach (var stop in _stops)
            stop.PropertyChanged -= StopChanged;

        _stops.Clear();
        foreach (var stop in stops)
            AddStop(stop);

        SelectedStop = _stops.Count == 0 ? null : _stops[0];
    }

    public void InsertStop(double offset)
    {
        offset = Math.Clamp(offset, 0, 1);
        var stop = new EditorGradientStop(SampleColor(offset), offset);
        AddStop(stop);
        SelectedStop = stop;
        OnBrushEdited();
    }

    public void RemoveSelectedStop()
    {
        if (_stops.Count <= 2 || SelectedStop is not { } stop)
            return;

        var index = _stops.IndexOf(stop);
        stop.PropertyChanged -= StopChanged;
        _stops.RemoveAt(index);
        SelectedStop = _stops[Math.Min(index, _stops.Count - 1)];
        OnBrushEdited();
    }

    public void ReverseStops()
    {
        if (_stops.Count == 0)
            return;

        _updatingStops = true;
        try
        {
            foreach (var stop in _stops)
                stop.Offset = 1 - stop.Offset;
        }
        finally
        {
            _updatingStops = false;
        }

        OnBrushEdited();
    }

    private void AddStop(EditorGradientStop stop)
    {
        stop.PropertyChanged += StopChanged;
        _stops.Add(stop);
    }

    private Color SampleColor(double offset)
    {
        EditorGradientStop? left = null, right = null;
        foreach (var stop in _stops)
        {
            if (stop.Offset <= offset)
            {
                if (left == null || stop.Offset >= left.Offset)
                    left = stop;
            }
            else if (right == null || stop.Offset < right.Offset)
            {
                right = stop;
            }
        }

        if (left == null)
            return right?.Color ?? Color;
        if (right == null)
            return left.Color;

        var fraction = (offset - left.Offset) / (right.Offset - left.Offset);
        int Blend(byte a, byte b) => (int)Math.Round(a + (b - a) * fraction);
        var from = left.Color;
        var to = right.Color;
        return Color.FromArgb(Blend(from.A, to.A), Blend(from.R, to.R), Blend(from.G, to.G), Blend(from.B, to.B));
    }

    private void StopChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_updatingStops)
            return;

        if (sender is EditorGradientStop stop && ReferenceEquals(stop, SelectedStop) && e.PropertyName == nameof(EditorGradientStop.Color))
            SetColor(stop.Color, editStop: false);

        if (Kind != BrushKind.Solid)
            OnBrushEdited();
    }

    private void SetHsb(ref double channel, double value, [CallerMemberName] string? property = null)
    {
        if (double.IsFinite(value) && SetProperty(ref channel, Math.Clamp(value, 0, 1), property))
            SetColor(ColorHelper.ColorFromAhsb(_alpha, _hue, _saturation, _brightness), editStop: true, updateChannels: false);
    }

    private void SetColor(Color color, bool editStop, bool updateChannels = true)
    {
        if (_color.ToArgb() == color.ToArgb())
            return;

        OnPropertyChanging(nameof(Color));
        _color = color;
        if (updateChannels)
        {
            var (hue, saturation, brightness) = ColorHelper.HsbFromColor(color);
            SetProperty(ref _hue, hue, nameof(Hue));
            SetProperty(ref _saturation, saturation, nameof(Saturation));
            SetProperty(ref _brightness, brightness, nameof(Brightness));
            SetProperty(ref _alpha, color.A / 255d, nameof(Alpha));
        }

        OnPropertyChanged(nameof(Color));
        if (!editStop)
            return;

        if (Kind == BrushKind.Solid)
            OnBrushEdited();
        else if (SelectedStop is { } stop)
            stop.Color = color;
    }

    private void OnBrushEdited() => BrushEdited?.Invoke(this, EventArgs.Empty);
}
