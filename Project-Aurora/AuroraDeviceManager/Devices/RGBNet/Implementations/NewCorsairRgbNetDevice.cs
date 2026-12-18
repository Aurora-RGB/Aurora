using Common.Devices;
using RGB.NET.Core;
using RGB.NET.Devices.Corsair;

namespace AuroraDeviceManager.Devices.RGBNet.Implementations;

public sealed class NewCorsairRgbNetDevice : RgbNetDevice
{
    public override string DeviceName => "Corsair v4 (RGB.NET)";

    protected override IRGBDeviceProvider CreateProvider()
    {
        return new CorsairDeviceProvider(new CorsairDeviceProviderOptions
        {
            StartTimeout = StartTimeout,
            LibrarySearchPaths = [NativeLibraryPath("iCUESDK.x64_2019.dll")],
            ExclusiveAccess = Global.DeviceConfig.VarRegistry.GetVariable<bool>($"{DeviceName}_exclusive"),
            ConnectionTimeout = TimeSpan.FromSeconds(5)
        });
    }
    protected override void RegisterVariables(VariableRegistry variableRegistry)
    {
        base.RegisterVariables(variableRegistry);
        variableRegistry.Register($"{DeviceName}_exclusive", false, "Request exclusive control");
    }
}
