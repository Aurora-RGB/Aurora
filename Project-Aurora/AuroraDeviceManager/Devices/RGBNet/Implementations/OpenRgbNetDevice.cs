using Common.Devices;
using Common.Devices.RGBNet;
using RGB.NET.Core;
using RGB.NET.Devices.OpenRGB;

namespace AuroraDeviceManager.Devices.RGBNet.Implementations;

public sealed class OpenRgbNetDevice : RgbNetDevice
{
    public override string DeviceName => "OpenRGB (RGB.NET)";

    protected override IRGBDeviceProvider CreateProvider()
    {
        var config = Global.DeviceConfig;
        return new OpenRGBDeviceProvider(new OpenRGBDeviceProviderOptions
        {
            StartTimeout = StartTimeout,
            ClientName = "Aurora (RGB.NET)",
            Servers = [new OpenRGBServerDefinition(config.VarRegistry.GetString($"{DeviceName}_ip"),
                config.VarRegistry.GetVariable<int>($"{DeviceName}_port"))],
            IncludeDevicesWithoutDirectMode = config.DangerousOpenRgbNonDirectEnable
        });
    }

    protected override DeviceKeys GetDefaultKey(LedId led) =>
        RgbNetKeyMappings.KeyNames.TryGetValue(led, out var key)
            ? key
            : Global.DeviceConfig.VarRegistry.GetVariable<DeviceKeys>($"{DeviceName}_fallback_key");

    protected override void RegisterVariables(VariableRegistry variableRegistry)
    {
        base.RegisterVariables(variableRegistry);
        variableRegistry.Register($"{DeviceName}_ip", "127.0.0.1", "IP Address");
        variableRegistry.Register($"{DeviceName}_port", 6742, "Port", 65535, 1024);
        variableRegistry.Register($"{DeviceName}_fallback_key", DeviceKeys.Peripheral_Logo,
            "Key to use for unknown LEDs. Select NONE to disable");
    }
}
