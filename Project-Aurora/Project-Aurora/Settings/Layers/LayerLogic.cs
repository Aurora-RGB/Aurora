using System;
using System.Collections.Generic;
using System.Drawing;
using AuroraRgb.EffectsEngine;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AuroraRgb.Settings.Layers;

public partial class LayerHandlerPropertiesLogic : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PrimaryColor))]
    public partial Color? StoredPrimaryColor { get; set; }

    public Color? PrimaryColor { get => StoredPrimaryColor; set => StoredPrimaryColor = value; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Sequence))]
    public partial KeySequence? StoredSequence { get; set; }

    public KeySequence? Sequence { get => StoredSequence; set => StoredSequence = value; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Enabled))]
    public partial bool? StoredEnabled { get; set; }

    public bool? Enabled { get => StoredEnabled; set => StoredEnabled = value; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LayerOpacity))]
    public partial double? StoredLayerOpacity { get; set; }

    public double? LayerOpacity { get => StoredLayerOpacity; set => StoredLayerOpacity = value; }

    [ObservableProperty]
    public partial RenderMode? RenderMode { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Exclusion))]
    public partial KeySequence? StoredExclusion { get; set; }

    public KeySequence? Exclusion { get => StoredExclusion; set => StoredExclusion = value; }

    private static readonly Dictionary<string, Action<LayerHandlerPropertiesLogic, object?>> InnerSetters = new()
    {
        [nameof(StoredPrimaryColor)] = static (logic, value) => logic.StoredPrimaryColor = (Color?)value,
        [nameof(StoredSequence)] = static (logic, value) => logic.StoredSequence = value as KeySequence,
        [nameof(StoredEnabled)] = static (logic, value) => logic.StoredEnabled = (bool?)value,
        [nameof(StoredLayerOpacity)] = static (logic, value) => logic.StoredLayerOpacity = (double?)value,
        [nameof(StoredExclusion)] = static (logic, value) => logic.StoredExclusion = value as KeySequence
    };

    public virtual IReadOnlyDictionary<string, Action<LayerHandlerPropertiesLogic, object?>> SetterMap => InnerSetters;

    protected void SetPropertyWithAliases<T>(ref T storage, T value, params ReadOnlySpan<string> propertyNames)
    {
        if (EqualityComparer<T>.Default.Equals(storage, value))
            return;

        storage = value;
        foreach (var name in propertyNames)
            OnPropertyChanged(name);
    }
}

public class LayerHandlerPropertiesLogic<T> : LayerHandlerPropertiesLogic;
