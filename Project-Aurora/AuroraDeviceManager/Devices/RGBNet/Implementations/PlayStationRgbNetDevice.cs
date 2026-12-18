using Common.Devices;
using RGB.NET.Core;
using RGB.NET.Devices.PlayStation;

namespace AuroraDeviceManager.Devices.RGBNet.Implementations;

public sealed class PlayStationRgbNetDevice : RgbNetDevice
{
    public override string DeviceName => "PlayStation (RGB.NET)";

    protected override DeviceKeys GetDefaultKey(LedId led) =>
        led == LedId.GameController1 ? DeviceKeys.Peripheral_Logo : DeviceKeys.NONE;
    protected override IRGBDeviceProvider CreateProvider()
    {
        return new PlayStationDeviceProvider(new PlayStationDeviceProviderOptions
        {
            StartTimeout = StartTimeout
        });
    }
}

