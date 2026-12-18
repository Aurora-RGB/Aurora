using RGB.NET.Core;
using RGB.NET.Devices.Asus;

namespace AuroraDeviceManager.Devices.RGBNet.Implementations;

public sealed class AsusDevice : RgbNetDevice
{
    public override string DeviceName => "Asus (RGB.NET)";

    protected override IRGBDeviceProvider CreateProvider()
    {
        return new AsusDeviceProvider(new AsusDeviceProviderOptions
        {
            StartTimeout = StartTimeout
        });
    }
}
