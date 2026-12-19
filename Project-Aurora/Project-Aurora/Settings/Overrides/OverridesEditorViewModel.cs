using System;
using System.Collections.Generic;
using System.ComponentModel;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Settings.Overrides.Logic;
using CommunityToolkit.Mvvm.ComponentModel;
using PropertyChanged;

namespace AuroraRgb.Settings.Overrides;

[DoNotNotify]
internal sealed partial class OverridesEditorViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AvailableLayerProperties), nameof(Application))]
    public partial Layer? Layer { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedLogic), nameof(SelectedLogicType))]
    public partial LayerPropertyViewModel? SelectedProperty { get; set; }

    public IReadOnlyList<LayerPropertyViewModel> AvailableLayerProperties => Layer?.CachedPropertyList ?? [];
    public Application? Application => Layer?.AssociatedApplication;

    public IReadOnlyDictionary<string, Type?> OverrideTypes { get; } = new Dictionary<string, Type?>
    {
        ["None"] = null,
        ["Dynamic Value"] = typeof(OverrideDynamicValue),
        ["Lookup Table"] = typeof(OverrideLookupTable),
    };

    public IOverrideLogic? SelectedLogic =>
        SelectedProperty is { } property
        && Layer?.OverrideLogic?.TryGetValue(property.PropertyName, out var logic) == true
            ? logic
            : null;

    public Type? SelectedLogicType
    {
        get => SelectedLogic?.GetType();
        set
        {
            if (Layer is not { } layer || SelectedProperty is not { } property || SelectedLogicType == value)
                return;

            if (value == null)
                layer.RemoveOverrideLogic(property.PropertyName);
            else
                layer.SetOverrideLogic(property.PropertyName, ObjectFactories.OverrideLogics[value](property.PropertyType));
        }
    }

    partial void OnLayerChanged(Layer? oldValue, Layer? newValue)
    {
        if (oldValue != null)
            oldValue.PropertyChanged -= LayerPropertyChanged;

        SelectedProperty = null;
        if (newValue != null)
        {
            newValue.OverrideLogic ??= [];
            newValue.PropertyChanged += LayerPropertyChanged;
        }
    }

    private void LayerPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        switch (args.PropertyName)
        {
            case nameof(Layer.Handler):
                SelectedProperty = null;
                OnPropertyChanged(nameof(AvailableLayerProperties));
                break;
            case nameof(Layer.OverrideLogic):
                OnPropertyChanged(nameof(SelectedLogic));
                OnPropertyChanged(nameof(SelectedLogicType));
                break;
        }
    }
}
