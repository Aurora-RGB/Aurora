using RGB.NET.Core;
using RGB.NET.Devices.Msi;

namespace AuroraDeviceManager.Devices.RGBNet.Implementations;

public sealed class MsiDevice : RgbNetDevice
{
    public override string DeviceName => "MSI (RGB.NET)";

    protected override IRGBDeviceProvider CreateProvider()
    {
        return new MsiDeviceProvider(new MsiDeviceProviderOptions
        {
            StartTimeout = StartTimeout,
            LibrarySearchPaths = [NativeLibraryPath("MysticLight_SDK.dll")]
        });
    }
}
