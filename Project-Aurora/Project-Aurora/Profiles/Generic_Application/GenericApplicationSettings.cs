using AuroraRgb.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using PropertyChanged;

namespace AuroraRgb.Profiles.Generic_Application;

[DoNotNotify]
public partial class GenericApplicationSettings : ApplicationSettings
{
    [ObservableProperty]
    public partial string[] AdditionalProcesses { get; set; } = [];
}
