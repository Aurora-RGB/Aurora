using AuroraDeviceManager.Utils;
using Microsoft.Win32;
using RGB.NET.Core;
using RGB.NET.Devices.Logitech;

namespace AuroraDeviceManager.Devices.RGBNet.Implementations;

public sealed class LogitechRgbNetDevice() : RgbNetDevice(true)
{
    private bool _sdkDetectedOff;

    protected override IRGBDeviceProvider Provider => LogitechDeviceProvider.Instance;

    public override string DeviceName => "Logitech (RGB.NET)";

    protected override async Task ConfigureProvider(CancellationToken cancellationToken)
    {
        await base.ConfigureProvider(cancellationToken);
        
        var ghubRunning = ProcessUtils.IsProcessRunning("lghub_agent");
        var ghubSdk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "LGHUB", "sdks", "sdk_legacy_led_x64.dll");
        var paths = LogitechDeviceProvider.PossibleX64NativePaths;
        paths.Clear();
        if (ghubRunning && File.Exists(ghubSdk))
            paths.Add(ghubSdk);
        paths.Add(Path.Combine(AppContext.BaseDirectory, "x64", "LogitechLedEnginesWrapper.dll"));

        if (!ghubRunning && !ProcessUtils.IsProcessRunning("lcore"))
        {
            _sdkDetectedOff = true;
            throw new DeviceProviderException(new ApplicationException("LGS or GHUB need to be running!"), false);
        }

        if (_sdkDetectedOff)
        {
            await Task.Delay(5000, cancellationToken);
        }

        _sdkDetectedOff = false;
    }

    protected override void OnInitialized()
    {
        foreach (var (_, trigger) in Provider.UpdateTriggers)
            trigger.Start();

        SystemEvents.SessionSwitch += SystemEventsOnSessionSwitch;
    }

    protected override bool OnShutdown()
    {
        SystemEvents.SessionSwitch -= SystemEventsOnSessionSwitch;

        return true;
    }

    #region Event handlers

    private async void SystemEventsOnSessionSwitch(object? sender, SessionSwitchEventArgs e)
    {
        if (!IsInitialized)
            return;
        
        switch (e.Reason)
        {
            case SessionSwitchReason.SessionLock:
            case SessionSwitchReason.SessionLogoff:
                await Shutdown();
                SystemEvents.SessionSwitch += SystemEventsOnSessionSwitch;
                break;
            case SessionSwitchReason.SessionLogon:
            case SessionSwitchReason.SessionUnlock:
                await Task.Delay(TimeSpan.FromSeconds(4));
                await Initialize();
                break;
        }
    }

    #endregion
}