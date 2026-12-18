using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using AuroraDeviceManager.Devices.RGBNet;
using AuroraDeviceManager.Devices.ScriptedDevice;
using AuroraDeviceManager.Utils;
using Common;
using Common.Data;
using Common.Devices;
using Common.Devices.RGBNet;
using Microsoft.Win32;
using RGB.NET.Core;
using RgbNetColor = RGB.NET.Core.Color;

namespace AuroraDeviceManager.Devices;

public sealed class DeviceManager : IDisposable
{
    private bool _suspended;
    private bool _disposed;
    private readonly MemorySharedStruct<DeviceManagerInfo> _deviceInformations;

    private List<DeviceContainer> DeviceContainers { get; } = [];

    private IEnumerable<DeviceContainer> InitializedDeviceContainers =>
        DeviceContainers.Where(d => d.Device.IsInitialized);

    public DeviceManager()
    {
        const string devicesPath = "Devices";
        var deviceLoaders = new IDeviceLoader[]
        {
            new AssemblyDeviceLoader(),
            new ScriptDeviceLoader(Path.Combine(Global.ExecutingDirectory, "Scripts", devicesPath)),
            new ScriptDeviceLoader(Path.Combine(Global.AppDataDirectory, "Scripts", devicesPath)),
            new DllDeviceLoader(Path.Combine(Global.ExecutingDirectory, "Plugins", devicesPath)),
            new DllDeviceLoader(Path.Combine(Global.AppDataDirectory, "Plugins", devicesPath))
        };

        foreach (var deviceLoader in deviceLoaders)
        {
            var enumerable = deviceLoader.LoadDevices()
                .Where(d => d != null)
                .Select(d => new DeviceContainer(d!));
            DeviceContainers.AddRange(enumerable);

            deviceLoader.Dispose();
        }

        _deviceInformations = new MemorySharedStruct<DeviceManagerInfo>(Constants.DeviceInformations, CreateDeviceManagerInfo());

        UpdateSharedDeviceInfos();
        _deviceInformations.UpdateRequested += (_, _) => { UpdateSharedDeviceInfos(); };

        SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
        
        Task.Run(ShareRemappableDevices);
    }

    private void UpdateSharedDeviceInfos()
    {
        Global.Logger.Information("Updating device infos");
        var a = CreateDeviceManagerInfo();
        _deviceInformations.WriteObject(a);
    }

    private DeviceManagerInfo CreateDeviceManagerInfo()
    {
        var devices = string.Join('~', DeviceContainers
            .Select(dc => dc.Device)
            .Select(d => d.DeviceName));

        return new DeviceManagerInfo(devices);
    }

    public void RegisterVariables()
    {
        foreach (var device in DeviceContainers)
        {
            device.UpdateVariables();
        }
    }

    public async Task InitializeDevices()
    {
        if (_suspended)
            return;

        var initializeTasks = DeviceContainers
            .Where(dc => dc.Device is { IsDoingWork: false })
            .Where(dc => dc.Device.IsInitialized ^ DeviceEnabled(dc))
            .Select(deviceContainer => deviceContainer.Device.IsInitialized
                ? deviceContainer.Disable()
                : deviceContainer.Enable())
            .ToList();

        if (!initializeTasks.Any())
            return;
        
        await Task.WhenAny(initializeTasks);
    }

    private static bool DeviceEnabled(DeviceContainer dc)
    {
        return Global.DeviceConfig.EnabledControllers.Contains(dc.Device.DeviceName);
    }

    public Task ShutdownDevices()
    {
        var startingDevices = DeviceContainers.Where(dc => dc.Device is { IsInitialized: false, IsDoingWork: true });
        var shutdownTasks = InitializedDeviceContainers.Union(startingDevices).Select(dc => dc.Disable());

        return Task.WhenAll(shutdownTasks);
    }

    public void UpdateDevices(Dictionary<DeviceKeys, SimpleColor> composition)
    {
        if (_disposed)
            return;
        foreach (var dc in InitializedDeviceContainers)
        {
            dc.UpdateDevice(composition);
        }
    }

    #region SystemEvents

    private async void SystemEvents_PowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        switch (e.Mode)
        {
            case PowerModes.Suspend:
                Global.Logger.Information("Suspending Devices");
                _suspended = true;
                await Task.Run(async () => await ShutdownDevices());
                break;
            case PowerModes.Resume:
                Global.Logger.Information("Resuming Devices -- PowerModes.Resume");
                Thread.Sleep(TimeSpan.FromSeconds(5));
                _suspended = false;
                await Task.Run(async () => await InitializeDevices());
                break;
        }
    }

    #endregion

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        SystemEvents.PowerModeChanged -= SystemEvents_PowerModeChanged;
        _deviceInformations.Dispose();
        foreach (var deviceContainer in DeviceContainers)
        {
            deviceContainer.Dispose();
        }
        DeviceContainers.Clear();
    }

    private readonly SemaphoreSlim _blinkLock = new(1);
    private const int BlinkCount = 7;

    private IEnumerable<RgbNetDevice> RgbNetControllers =>
        InitializedDeviceContainers.Select(container => container.Device).OfType<RgbNetDevice>();

    public void PreviewDeviceColor(string deviceId, SimpleColor color)
    {
        foreach (var controller in RgbNetControllers)
        {
            if (controller.WithDevice(deviceId, entry =>
                {
                    var rgbColor = RgbNetColor.FromArgb(color.A, color.R, color.G, color.B);
                    foreach (var led in entry.Device.Leds)
                        led.Color = rgbColor;
                }, render: true))
            {
                return;
            }
        }
    }

    public void EndCalibration()
    {
        foreach (var controller in RgbNetControllers)
            controller.EndPreview();
    }

    public async Task BlinkDevice(string deviceId, LedId ledId)
    {
        await _blinkLock.WaitAsync();
        RgbNetDevice? controller = null;
        try
        {
            controller = RgbNetControllers.FirstOrDefault(candidate => candidate.WithDevice(deviceId, _ => { }));
            if (controller == null)
                return;

            var white = RgbNetColor.FromRgb(255, 255, 255);
            var black = RgbNetColor.FromRgb(0, 0, 0);
            for (var i = 0; i < BlinkCount && !_disposed; i++)
            {
                var highlight = i % 2 == 1;
                if (!controller.WithDevice(deviceId, entry =>
                    {
                        foreach (var led in entry.Device.Leds)
                            led.Color = highlight && led.Id == ledId ? white : black;
                    }, render: true))
                {
                    break;
                }

                await Task.Delay(200);
            }
        }
        finally
        {
            controller?.EndPreview();
            _blinkLock.Release();
        }
    }
    public async Task ShareRemappableDevices()
    {
        Global.Logger.Information("Updating CurrentDevices.json");
        var initializedDevices = InitializedDeviceContainers.Select(dc => dc.Device).ToList();
        var rgbNetControllers = initializedDevices.OfType<RgbNetDevice>();

        var remappableDevices = (
            from rgbNetController in rgbNetControllers
            from entry in rgbNetController.GetConnectedDevices()
            let device = entry.Device
            let isEnabled = RgbNetDevice.IsEnabled(Global.DeviceConfig, entry)
            let calibration = RgbNetDevice.GetCalibration(Global.DeviceConfig, entry)
            let summary = $"{rgbNetController.DeviceName}: [{device.DeviceInfo.DeviceType}] {device.DeviceInfo.DeviceName}"
            let layout = device.Leds
            let leds = layout.Select(led => led.Id).ToList()
            select new RemappableDevice(isEnabled, entry.Id, summary, leds, calibration, true, entry.LegacyId,
                rgbNetController.GetDefaultKeys(layout), entry.LegacyLedIds)
        ).ToList();

        // Non-RGB.NET devices have no remappable leds but can still be calibrated.
        var calibratableDevices =
            from device in initializedDevices
            where device is not RgbNetDevice
            let deviceId = device.DeviceName
            let calibration = Global.DeviceConfig.DeviceColorCalibrations.GetValueOrDefault(deviceId, DeviceCalibration.Identity)
            select new RemappableDevice(true, deviceId, deviceId, [], calibration, false);

        remappableDevices.AddRange(calibratableDevices);

        var currentDevices = new CurrentDevices(remappableDevices);

        var json = JsonSerializer.Serialize(currentDevices, SourceGenerationContext.Default.CurrentDevices);
        var command = DeviceCommands.RemappableDevices + Constants.StringSplit + json;

        await SendCommand(command);
    }

    public void RemapKey(string deviceId, LedId deviceLed, DeviceKeys? remappedKey)
    {
        foreach (var controller in RgbNetControllers)
        {
            if (controller.WithDevice(deviceId, entry =>
                {
                    if (entry.Device.Leds[deviceLed] == null)
                        return;

                    var mapping = DeviceMappingConfig.Config.GetOrMigrate(entry.Id, entry.LegacyId, entry.LegacyLedIds);
                    if (remappedKey is { } key)
                        mapping.KeyMapper[deviceLed] = key;
                    else
                        mapping.KeyMapper.Remove(deviceLed);
                }))
            {
                return;
            }
        }
    }

    public async Task Enable(string deviceController)
    {
        await DeviceContainers.First(dc => dc.Device.DeviceName == deviceController).Enable();
    }

    public async Task Disable(string deviceController)
    {
        await DeviceContainers.First(dc => dc.Device.DeviceName == deviceController).Disable();
    }

    public async Task EnableDevice(string deviceId)
    {
        var config = Global.DeviceConfig;
        config.DisabledControllerDevices.Remove(deviceId);
        foreach (var controller in RgbNetControllers)
        {
            if (controller.WithDevice(deviceId, entry =>
                {
                    if (entry.LegacyId != null)
                        config.DisabledControllerDevices.Remove(entry.LegacyId);
                }))
            {
                break;
            }
        }
        await ShareRemappableDevices();
        await ConfigManager.SaveDeviceConfig();
    }

    public async Task DisableDevice(string deviceId)
    {
        if (!Global.DeviceConfig.DisabledControllerDevices.Contains(deviceId))
            Global.DeviceConfig.DisabledControllerDevices.Add(deviceId);
        await ShareRemappableDevices();
        await ConfigManager.SaveDeviceConfig();
    }

    private readonly byte[] _end = [.. "\n"u8];

    private async Task SendCommand(string command)
    {
        await SendCommand(Encoding.UTF8.GetBytes(command));
    }

    private async Task SendCommand(byte[] command)
    {
        await using var client = new NamedPipeClientStream(".", Constants.AuroraInterfacePipe, PipeDirection.Out, PipeOptions.Asynchronous);
        await client.ConnectAsync(2000);
        if (!client.IsConnected)
            return;
        
        await client.WriteAsync(command, 0, command.Length);
        await client.WriteAsync(_end, 0, _end.Length);
        
        await client.FlushAsync();
    }
}
