using System.IO;
using System.Windows;
using AuroraRgb.Utils.Steam;

namespace AuroraRgb.Profiles.TheTalosPrinciple;

/// <summary>
/// Interaction logic for Control_TalosPrinciple.xaml
/// </summary>
public partial class Control_TalosPrinciple
{
    private readonly Application _profileManager;

    public Control_TalosPrinciple(Application profile)
    {
        InitializeComponent();

        _profileManager = profile;

        //Apply LightFX Wrapper, if needed.
        if (_profileManager.Settings?.InstallationCompleted ?? true) return;
        InstallWrapper();
        _profileManager.Settings.CompleteInstallation();
    }

    private void patch_button_Click(object? sender, RoutedEventArgs e)
    {
        if (InstallWrapper())
            MessageBox.Show("Aurora LightFX Wrapper installed successfully.");
        else
            MessageBox.Show("Aurora LightFX Wrapper could not be installed.\r\nGame is not installed.");
    }

    private void unpatch_button_Click(object? sender, RoutedEventArgs e)
    {
        if (UninstallWrapper())
            MessageBox.Show("Aurora LightFX Wrapper uninstalled successfully.");
        else
            MessageBox.Show("Aurora LightFX Wrapper could not be uninstalled.\r\nGame is not installed.");
    }

    private bool InstallWrapper(string? installpath = null)
    {
        if (string.IsNullOrWhiteSpace(installpath))
            installpath = SteamUtils.GetGamePath(257510);


        if (string.IsNullOrWhiteSpace(installpath)) return false;
        //86
        var pathDirectory = Path.Combine(installpath, "Bin");
        Directory.CreateDirectory(pathDirectory);
        var path = Path.Combine(pathDirectory, "LightFX.dll");

        using (var wrapper = EmbeddedResource_Resources_Win32.Aurora_LightFXWrapper_dll.GetStream())
        using (var destination = File.Create(path))
        {
            wrapper.CopyTo(destination);
        }

        //64
        var path64Directory = Path.Combine(installpath, "Bin", "x64");
        Directory.CreateDirectory(path64Directory);
        var path64 = Path.Combine(path64Directory, "LightFX.dll");

        using (var wrapper = EmbeddedResource_Resources_Win64.Aurora_LightFXWrapper_dll.GetStream())
        using (var destination = File.Create(path64))
        {
            wrapper.CopyTo(destination);
        }

        return true;

    }

    private bool UninstallWrapper()
    {
        var installPath = SteamUtils.GetGamePath(257510);
        if (string.IsNullOrWhiteSpace(installPath)) return false;
        //86
        var path = Path.Combine(installPath, "Bin", "LightFX.dll");

        if (File.Exists(path))
            File.Delete(path);

        //64
        var path64 = Path.Combine(installPath, "Bin", "x64", "LightFX.dll");

        if (File.Exists(path64))
            File.Delete(path64);

        return true;
    }
}
