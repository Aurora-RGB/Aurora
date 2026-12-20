using AuroraRgb.Settings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AuroraRgb.Profiles.Generic_Application;

public partial class GenericApplicationSettings : ApplicationSettings
{
    [ObservableProperty]
    public partial string[] AdditionalProcesses { get; set; } = [];
}
