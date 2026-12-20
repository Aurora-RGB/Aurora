using AuroraRgb.Settings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AuroraRgb.Profiles.RocketLeague;

public partial class RlSettings : FirstTimeApplicationSettings
{
    [ObservableProperty]
    public partial int SocketPort { get; set; } = 49123;
}
