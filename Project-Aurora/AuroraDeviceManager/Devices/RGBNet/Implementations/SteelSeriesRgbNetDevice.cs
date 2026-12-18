using RGB.NET.Core;
using RGB.NET.Devices.SteelSeries;

namespace AuroraDeviceManager.Devices.RGBNet.Implementations;

public sealed class SteelSeriesRgbNetDevice : RgbNetDevice
{
    public override string DeviceName => "SteelSeries (RGB.NET)";

    protected override IRGBDeviceProvider CreateProvider()
    {
        return new SteelSeriesDeviceProvider(new SteelSeriesDeviceProviderOptions
        {
            StartTimeout = StartTimeout
        });
    }
}
