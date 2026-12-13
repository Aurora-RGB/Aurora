namespace Aurora.Ipc;

public static class AuroraProtocol
{
    public const string AuroraProcess = "AuroraRgb";
    public const string DevicesProcess = "AuroraDeviceManager";
    public const string TrayProcess = "AuroraTray";

    public const string AuroraPipe = @"aurora\interface";
    public const string DevicesPipe = @"Aurora\DeviceManager";

    public const string Restore = "restore";
    public const string RestartAurora = "restartAurora";
    public const string QuitAurora = "quitAurora";
    public const string RestartAll = "restartAll";
    public const string QuitAll = "shutdown";
    public const string StartDevices = "startDevices";
    public const string RestartDevices = "restartDevices";
    public const string QuitDevices = "quitDevices";

    // Commands accepted directly by the Device Manager pipe.
    public const string ReloadControllers = "restart";
    public const string QuitDeviceManager = "quit";
}
