using System;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Utils;
using CommunityToolkit.Mvvm.ComponentModel;
using PropertyChanged;

namespace AuroraRgb.Settings.Overrides;

[DoNotNotify]
public partial class LayerPropertyViewModel : ObservableObject, IDisposable
{
    private readonly Layer? _layer;

    public string PropertyName { get; }
    public string DisplayName { get; }
    public Type PropertyType { get; }
    [ObservableProperty]
    public partial Type? OverrideType { get; set; }

    public LayerPropertyViewModel(PropertyInfo layerPropertyPropertyInfo, Layer layer)
    {
        _layer = layer;
        PropertyName = layerPropertyPropertyInfo.Name;
        DisplayName =
            layerPropertyPropertyInfo.GetCustomAttributes<LogicOverridableAttribute>(true).FirstOrDefault()
            ?.Name // Get the name specified in the attribute (so it is prettier for the user),
            ?? layerPropertyPropertyInfo.Name.TrimStart('_').CamelCaseToSpaceCase(); //  but if one wasn't provided, pretty-print the code name
        PropertyType = Nullable.GetUnderlyingType(layerPropertyPropertyInfo.PropertyType) ??
                       layerPropertyPropertyInfo.PropertyType; // If the property is a nullable type (e.g. bool?), will instead return the non-nullable type (bool)
        UpdateOverrideType();
        layer.PropertyChanged += LayerPropertyChanged;
    }

    public LayerPropertyViewModel(string propertyName, string displayName, Type propertyType)
    {
        PropertyName = propertyName;
        DisplayName = displayName;
        PropertyType = propertyType;
    }

    private void LayerPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(Layer.OverrideLogic))
            UpdateOverrideType();
    }

    private void UpdateOverrideType() =>
        OverrideType = _layer?.OverrideLogic?.TryGetValue(PropertyName, out var value) == true
            ? value?.GetType()
            : null;

    public void Dispose()
    {
        if (_layer != null)
            _layer.PropertyChanged -= LayerPropertyChanged;
    }
}
