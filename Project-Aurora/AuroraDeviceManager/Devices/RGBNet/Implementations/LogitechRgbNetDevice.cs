using RGB.NET.Core;
using RGB.NET.Devices.Logitech;

namespace AuroraDeviceManager.Devices.RGBNet.Implementations;

public sealed class LogitechRgbNetDevice : RgbNetDevice
{
    public override string DeviceName => "Logitech (RGB.NET)";

    protected override IRGBDeviceProvider CreateProvider()
    {
        return new LogitechDeviceProvider(new LogitechDeviceProviderOptions
        {
            StartTimeout = StartTimeout,
            LibrarySearchPaths = [NativeLibraryPath("LogitechLedEnginesWrapper.dll")]
        });
    }
}
