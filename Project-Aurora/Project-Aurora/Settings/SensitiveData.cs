using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using PropertyChanged;

namespace AuroraRgb.Settings;

[DoNotNotify]
public partial class SensitiveData : ObservableObject
{
    public static readonly string ConfigFile = Path.Combine(Global.AppDataDirectory, "Sensitive.json");

    [ObservableProperty]
    public partial double Lat { get; set; }
    [ObservableProperty]
    public partial double Lon { get; set; }
    [ObservableProperty]
    public partial string ObsWebSocketPassword { get; set; } = "";
}
