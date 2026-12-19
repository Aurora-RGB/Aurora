using System;
using System.Collections.ObjectModel;
using AuroraRgb.Settings.Layers;
using CommunityToolkit.Mvvm.ComponentModel;
using PropertyChanged;
using Application = AuroraRgb.Profiles.Application;

namespace AuroraRgb.Settings.Controls;

[DoNotNotify]
public sealed class LayerListViewModel(string title, string? hint = null) : ObservableObject
{
    public string Title { get; } = title;
    public string? Hint { get; } = hint;
    public bool HasHint => Hint != null;
    public Application? Application { get; private set; }
    public ObservableCollection<Layer>? Layers { get; private set; }

    public Layer? SelectedLayer
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
                return;

            if (value != null && Application is { } application &&
                !ReferenceEquals(value.AssociatedApplication, application))
                value.SetProfile(application);
            SetProperty(ref field, value);
        }
    }

    internal void SetLayers(Application? application, ObservableCollection<Layer>? layers)
    {
        Application = application;
        if (ReferenceEquals(Layers, layers))
            return;

        Layers = layers;
        if (SelectedLayer is { } layer && layers?.Contains(layer) != true)
            SelectedLayer = null;
        OnPropertyChanged(nameof(Layers));
    }

    internal void SelectFirstLayer()
    {
        if (SelectedLayer == null && Layers is { Count: > 0 } layers)
            SelectedLayer = layers[0];
    }
}
