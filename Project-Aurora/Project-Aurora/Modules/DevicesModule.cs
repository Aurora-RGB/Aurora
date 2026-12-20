using System.Threading.Tasks;
using AuroraRgb.Devices;

namespace AuroraRgb.Modules;

public sealed class DevicesModule(AuroraControlInterface auroraControlInterface, Task updateCleanupTask) : AuroraModule
{
    public Task<DeviceManager> DeviceManager => _taskSource.Task;

    private readonly TaskCompletionSource<DeviceManager> _taskSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private DeviceManager? _deviceManager;

    protected override async Task Initialize()
    {
        await updateCleanupTask;

        Global.logger.Information("Loading Device Manager...");

        _deviceManager = new DeviceManager(auroraControlInterface);
        auroraControlInterface.DeviceManager = _deviceManager;
        _taskSource.SetResult(_deviceManager);

        await _deviceManager.InitializeDevices();
        Global.logger.Information("Loaded Device Manager");
    }

    public override async ValueTask DisposeAsync()
    {
        await _deviceManager?.ShutdownDevices()!;
        _deviceManager?.Dispose();
    }
}
