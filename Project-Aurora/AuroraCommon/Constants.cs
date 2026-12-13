using Common.Devices;

namespace Common;

public static class Constants
{
    public const string DeviceManagerPipe = Aurora.Ipc.AuroraProtocol.DevicesPipe;
    public const string AuroraInterfacePipe = Aurora.Ipc.AuroraProtocol.AuroraPipe;

    public static readonly int MaxKeyId = DeviceKeysMetadata.MaximumValue;
    
    public const string DeviceLedMap = "DeviceLedMap";
    public const string DeviceInformations = "DeviceInformations";

    public const char StringSplit = '~';
}
