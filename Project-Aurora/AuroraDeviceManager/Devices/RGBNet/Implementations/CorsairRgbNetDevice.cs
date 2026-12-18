using RGB.NET.Core;
using RGB.NET.Devices.CorsairLegacy;

namespace AuroraDeviceManager.Devices.RGBNet.Implementations;

public sealed class CorsairRgbNetDevice : RgbNetDevice
{
    public override string DeviceName => "Corsair (RGB.NET)";

    protected override IRGBDeviceProvider CreateProvider()
    {
        return new CorsairLegacyDeviceProvider(new CorsairLegacyDeviceProviderOptions
        {
            StartTimeout = StartTimeout,
            LibrarySearchPaths = [NativeLibraryPath("CUESDK.x64_2019.dll")]
        });
    }
}
