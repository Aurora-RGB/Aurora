using AuroraRgb.Settings;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PropertyChanged;

namespace AuroraRgb.Controls;

[DoNotNotify]
public sealed partial class WindowFirstTimeViewModel : ObservableObject
{
    private readonly Configuration _configuration;

    public WindowFirstTimeViewModel(Configuration configuration)
    {
        _configuration = configuration;
        SetupRequired = configuration.AutoInstallGsi == null;
        AutoGsiEnabled = configuration.AutoInstallGsi;
        AutoUpdateEnabled = configuration.UpdateBackground;
    }

    public bool SetupRequired { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AutoGsiYes))]
    [NotifyPropertyChangedFor(nameof(AutoGsiNo))]
    [NotifyPropertyChangedFor(nameof(CanContinue))]
    public partial bool? AutoGsiEnabled { get; private set; }

    [ObservableProperty]
    public partial bool AutoUpdateEnabled { get; set; }

    [ObservableProperty]
    public partial bool ShowUnsafeDrivers { get; set; }

    [ObservableProperty]
    public partial bool ShowPawnIo { get; set; }

    public bool AutoGsiYes => AutoGsiEnabled == true;
    public bool AutoGsiNo => AutoGsiEnabled == false;

    public bool CanContinue => AutoGsiEnabled != null;
    [RelayCommand]
    private void SetAutoGsiYes()
    {
        AutoGsiEnabled = true;
    }

    [RelayCommand]
    private void SetAutoGsiNo()
    {
        AutoGsiEnabled = false;
    }

    partial void OnAutoGsiEnabledChanged(bool? value) =>
        _configuration.AutoInstallGsi = value;

    partial void OnAutoUpdateEnabledChanged(bool value) =>
        _configuration.UpdateBackground = value;
}
