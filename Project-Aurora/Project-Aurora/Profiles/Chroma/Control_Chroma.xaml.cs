using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using AuroraRgb.Modules;
using AuroraRgb.Modules.Razer;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Scripting.Utils;

namespace AuroraRgb.Profiles.Chroma;

[INotifyPropertyChanged]
public partial class Control_Chroma
{
    private bool _refreshingPrograms;
    public ObservableCollection<string> EnabledPrograms { get; } = [];
    public ObservableCollection<string> ExcludedPrograms { get; } = [];
    [ObservableProperty]
    public partial string SelectedEnabledProgram { get; set; } = "";
    [ObservableProperty]
    public partial string SelectedExcludedProgram { get; set; } = "";

    public Control_Chroma(Application _)
    {
        InitializeComponent();
        RefreshEnabledPrograms();

        ChromaRegistrySettings().ChromaAppsChanged += ProfileOnChromaAppsChanged;
        ExcludedPrograms.CollectionChanged += ExcludedProgramsOnCollectionChanged;
    }

    private void Control_Chroma_OnUnloaded(object? sender, RoutedEventArgs e)
    {
        ChromaRegistrySettings().ChromaAppsChanged -= ProfileOnChromaAppsChanged;
    }

    private void ProfileOnChromaAppsChanged(object? sender, EventArgs e)
    {
        Dispatcher.InvokeAsync(RefreshEnabledPrograms, DispatcherPriority.Input);
    }

    private void ExcludedProgramsOnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!_refreshingPrograms)
            ChromaRegistrySettings().SetExcludedPrograms(ExcludedPrograms.ToList());
    }

    private void RefreshEnabledPrograms()
    {
        var settings = ChromaRegistrySettings();
        var disabledApps = settings.ExcludedPrograms;
        var enabledApps = settings.AllChromaApps.Except(disabledApps);

        _refreshingPrograms = true;
        try
        {
            EnabledPrograms.Clear();
            EnabledPrograms.AddRange(enabledApps);
            ExcludedPrograms.Clear();
            ExcludedPrograms.AddRange(disabledApps);
        }
        finally
        {
            _refreshingPrograms = false;
        }
    }

    private void ExcludedAdd_Click(object? sender, RoutedEventArgs e)
    {
        var selection = SelectedEnabledProgram;
        if (string.IsNullOrEmpty(selection)) return;

        ChromaRegistrySettings().ChromaAppsChanged -= ProfileOnChromaAppsChanged;
        ExcludedPrograms.Add(selection);
        EnabledPrograms.Remove(selection);
        ChromaRegistrySettings().ChromaAppsChanged += ProfileOnChromaAppsChanged;
    }

    private void ExcludedRemove_Click(object? sender, RoutedEventArgs e)
    {
        var selection = SelectedExcludedProgram;
        if (string.IsNullOrEmpty(selection)) return;

        ChromaRegistrySettings().ChromaAppsChanged -= ProfileOnChromaAppsChanged;
        EnabledPrograms.Add(selection);
        ExcludedPrograms.Remove(selection);
        ChromaRegistrySettings().ChromaAppsChanged += ProfileOnChromaAppsChanged;
    }

    private static ChromaRegistrySettings ChromaRegistrySettings()
    {
        return RazerSdkModule.RzSdkManager.Result.ChromaRegistrySettings;
    }
}
