using RGB.NET.Core;
using RGB.NET.Devices.Wooting;

namespace AuroraDeviceManager.Devices.RGBNet.Implementations;

public sealed class WootingRgbNetDevice : RgbNetDevice
{
    public override string DeviceName => "Wooting (RGB.NET)";

    protected override IRGBDeviceProvider CreateProvider()
    {
        return new WootingDeviceProvider(new WootingDeviceProviderOptions
        {
            StartTimeout = StartTimeout,
            LibrarySearchPaths = [NativeLibraryPath("wooting-rgb-sdk64.dll")]
        });
    }
}
