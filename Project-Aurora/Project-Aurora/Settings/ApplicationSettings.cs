using System.Text.Json.Serialization;
using AuroraRgb.Profiles.EliteDangerous;
using AuroraRgb.Profiles.Generic_Application;
using AuroraRgb.Profiles.RocketLeague;
using CommunityToolkit.Mvvm.ComponentModel;
using PropertyChanged;

namespace AuroraRgb.Settings;

[JsonSerializable(typeof(ApplicationSettings))]
[JsonSerializable(typeof(FirstTimeApplicationSettings))]
[JsonSerializable(typeof(NewJsonApplicationSettings))]
[JsonSerializable(typeof(GenericApplicationSettings))]
[JsonSerializable(typeof(PluginManagerSettings))]
[JsonSerializable(typeof(EliteDangerousSettings))]
[JsonSerializable(typeof(RlSettings))]
[JsonSourceGenerationOptions(WriteIndented = true)]
public partial class SettingsJsonContext : JsonSerializerContext;

[DoNotNotify]
public partial class ApplicationSettings : ObservableObject
{
    [ObservableProperty]
    public partial bool IsEnabled { get; set; } = true;
    [ObservableProperty]
    public partial bool IsOverlayEnabled { get; set; } = true;
    [ObservableProperty]
    public partial bool Hidden { get; set; } = false;
    [ObservableProperty]
    public partial string SelectedProfile { get; set; } = "default";

    public virtual bool InstallationCompleted => true;

    public virtual void CompleteInstallation()
    {
    }
}

[DoNotNotify]
public partial class FirstTimeApplicationSettings : ApplicationSettings
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(InstallationCompleted))]
    public partial bool IsFirstTimeInstalled { get; private set; }

    public override bool InstallationCompleted => IsFirstTimeInstalled;

    public FirstTimeApplicationSettings()
    {
    }

    [method: JsonConstructor]
    public FirstTimeApplicationSettings(bool isFirstTimeInstalled)
    {
        IsFirstTimeInstalled = isFirstTimeInstalled;
    }

    public override void CompleteInstallation()
    {
        IsFirstTimeInstalled = true;
    }
}

[DoNotNotify]
public partial class NewJsonApplicationSettings : ApplicationSettings
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(InstallationCompleted))]
    public partial bool IsNewJsonInstalled { get; private set; }

    public override bool InstallationCompleted => IsNewJsonInstalled;

    public NewJsonApplicationSettings()
    {
    }

    [method: JsonConstructor]
    public NewJsonApplicationSettings(bool isNewJsonInstalled)
    {
        IsNewJsonInstalled = isNewJsonInstalled;
    }
    
    public override void CompleteInstallation()
    {
        IsNewJsonInstalled = true;
    }
}
