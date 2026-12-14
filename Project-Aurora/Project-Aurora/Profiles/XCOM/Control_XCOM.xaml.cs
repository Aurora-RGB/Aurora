using System.IO;
using System.Windows;
using AuroraRgb.Utils.Steam;

namespace AuroraRgb.Profiles.XCOM;

/// <summary>
/// Interaction logic for Control_XCOM.xaml
/// </summary>
public partial class Control_XCOM
{
    private readonly Application _profileManager;

    public Control_XCOM(Application profile)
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
            installpath = SteamUtils.GetGamePath(200510);

        if (string.IsNullOrWhiteSpace(installpath)) return false;
        var pathDirectory = Path.Combine(installpath, "Binaries", "Win32");
        Directory.CreateDirectory(pathDirectory);
        var path = Path.Combine(pathDirectory, "LightFX.dll");

        using var wrapper = EmbeddedResource_Resources_Win32.Aurora_LightFXWrapper_dll.GetStream();
        using var destination = File.Create(path);
        wrapper.CopyTo(destination);

        return true;

    }

    private bool UninstallWrapper()
    {
        var installPath = SteamUtils.GetGamePath(200510);
        if (string.IsNullOrWhiteSpace(installPath)) return false;
        var path = Path.Combine(installPath, "Binaries", "Win32", "LightFX.dll");

        if (File.Exists(path))
            File.Delete(path);

        return true;

    }
}
