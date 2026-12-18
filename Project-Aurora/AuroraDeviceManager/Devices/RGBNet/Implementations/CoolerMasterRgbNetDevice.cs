using RGB.NET.Core;
using RGB.NET.Devices.CoolerMaster;

namespace AuroraDeviceManager.Devices.RGBNet.Implementations;

public sealed class CoolerMasterRgbNetDevice : RgbNetDevice
{
    public override string DeviceName => "CoolerMaster (RGB.NET)";

    protected override IRGBDeviceProvider CreateProvider()
    {
        return new CoolerMasterDeviceProvider(new CoolerMasterDeviceProviderOptions
        {
            StartTimeout = StartTimeout,
            LibrarySearchPaths = [NativeLibraryPath("CMSDK.dll")]
        });
    }
}
