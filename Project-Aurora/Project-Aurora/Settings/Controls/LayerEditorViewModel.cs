using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Settings.Overrides;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AuroraRgb.Settings.Controls;

internal sealed partial class LayerEditorViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOverrides))]
    [NotifyCanExecuteChangedFor(nameof(ResetLayerCommand))]
    [NotifyCanExecuteChangedFor(nameof(ToggleSettingsCommand), nameof(ToggleOverridesCommand))]
    public partial Layer? Layer { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HandlerType), nameof(ExclusionEnabled), nameof(ExclusionMask))]
    [NotifyPropertyChangedFor(nameof(OpacityPercent), nameof(OpacityText))]
    public partial ILayerHandler? Handler { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<LayerHandlerMeta> AvailableLayerTypes { get; private set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ResetLayerCommand))]
    [NotifyCanExecuteChangedFor(nameof(ToggleSettingsCommand), nameof(ToggleOverridesCommand))]
    public partial bool IsLoadingEditor { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSettings), nameof(ShowOverrides), nameof(HeaderInteractive))]
    [NotifyPropertyChangedFor(nameof(SettingsButtonVisible), nameof(OverridesButtonVisible))]
    private partial Panel ActivePanel { get; set; }

    public Type? HandlerType => Handler?.GetType();
    public OverridesEditorViewModel Overrides { get; } = new();
    public bool ShowSettings => ActivePanel == Panel.Settings;
    public bool ShowOverrides => ActivePanel == Panel.Overrides;
    public bool HeaderInteractive => ActivePanel == Panel.None;
    public bool SettingsButtonVisible => !ShowOverrides;
    public bool OverridesButtonVisible => !ShowSettings;
    public bool HasOverrides => Layer?.OverrideLogic?.Values.Any(overrideLogic => overrideLogic != null) == true;

    public bool ExclusionEnabled
    {
        get => Handler?.StoredEnableExclusionMask ?? false;
        set
        {
            if (Handler is { } handler)
                SetProperty(ExclusionEnabled, value, handler, static (target, enabled) => target.StoredEnableExclusionMask = enabled);
        }
    }

    public KeySequence? ExclusionMask
    {
        get => Handler?.StoredExclusionMask;
        set
        {
            if (Handler is { } handler && value != null)
                SetProperty<ILayerHandler, KeySequence>(handler.StoredExclusionMask, value, ReferenceEqualityComparer.Instance, handler,
                    static (target, mask) => target.StoredExclusionMask = mask);
        }
    }

    public double OpacityPercent
    {
        get => (Handler?.StoredOpacity ?? 1d) * 100;
        set
        {
            if (Handler is { } handler
                && SetProperty(handler.StoredOpacity, (float)value / 100f, handler, static (target, opacity) => target.StoredOpacity = opacity))
            {
                OnPropertyChanged(nameof(OpacityText));
            }
        }
    }

    public string OpacityText => $"{(int)Math.Round(OpacityPercent)} %";

    partial void OnLayerChanged(Layer? oldValue, Layer? newValue)
    {
        if (oldValue != null)
            oldValue.PropertyChanged -= LayerPropertyChanged;
        if (newValue != null)
            newValue.PropertyChanged += LayerPropertyChanged;

        ActivePanel = Panel.None;
        Overrides.Layer = newValue;
        AvailableLayerTypes = newValue?.AssociatedApplication?.AllowedLayers
            .OrderBy(layer => layer.Order).ThenBy(layer => layer.Name).ToArray() ?? [];
        Handler = newValue?.Handler;
    }

    private void LayerPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        switch (args.PropertyName)
        {
            case nameof(Layer.Handler):
                ActivePanel = Panel.None;
                Handler = Layer?.Handler;
                break;
            case nameof(Layer.OverrideLogic):
                OnPropertyChanged(nameof(HasOverrides));
                break;
        }
    }

    private bool CanEditLayer() => Layer != null && !IsLoadingEditor;

    private bool CanResetLayer(LayerHandlerMeta? metadata) => metadata != null && CanEditLayer();

    [RelayCommand(CanExecute = nameof(CanResetLayer))]
    private void ResetLayer(LayerHandlerMeta? metadata)
    {
        if (Layer is not { } layer || !CanResetLayer(metadata))
            return;

        var previousHandler = layer.Handler;
        layer.Handler = metadata!.Create();
        previousHandler.Dispose();
        layer.AssociatedApplication?.SaveProfiles();
    }

    [RelayCommand(CanExecute = nameof(CanEditLayer))]
    private void ToggleSettings() => ActivePanel = ShowSettings ? Panel.None : Panel.Settings;

    [RelayCommand(CanExecute = nameof(CanEditLayer))]
    private void ToggleOverrides() => ActivePanel = ShowOverrides ? Panel.None : Panel.Overrides;

    private enum Panel
    {
        None,
        Settings,
        Overrides,
    }
}
