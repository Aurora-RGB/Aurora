namespace Common.Devices;

public static class DeviceCommands
{
    public const string Quit = Aurora.Ipc.AuroraProtocol.QuitDeviceManager;
    public const string Enable = "enable";
    public const string Disable = "disable";
    public const string EnableDevice = "enableDevice";
    public const string DisableDevice = "disableDevice";
    public const string Blink = "blink";
    public const string Remap = "remap";
    public const string Unmap = "unmap";
    public const string Share = "share";
    public const string Recalibrate = "recalibrate";
    public const string CalibrationPreview = "calibrationPreview";
    public const string CalibrationEnd = "calibrationEnd";

    // Aurora Interface
    public const string RemappableDevices = "remappableDevices";
}
