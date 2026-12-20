using System.Text.Json.Serialization;
using AuroraRgb.Settings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AuroraRgb.Profiles.EliteDangerous;


public partial class EliteDangerousSettings : FirstTimeApplicationSettings
{
    public EliteDangerousSettings()
    {
    }

    [method: JsonConstructor]
    public EliteDangerousSettings(bool isFirstTimeInstalled) : base(isFirstTimeInstalled)
    {
    }

    [ObservableProperty]
    public partial string GamePath { get; set; } = "";
}
