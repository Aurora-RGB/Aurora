using AuroraRgb.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using PropertyChanged;

namespace AuroraRgb.Profiles.RocketLeague;

[DoNotNotify]
public partial class RlSettings : FirstTimeApplicationSettings
{
    [ObservableProperty]
    public partial int SocketPort { get; set; } = 49123;
}
