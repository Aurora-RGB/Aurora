using System.Threading.Tasks;
using Aurora.Ipc;

namespace Aurora_Updater;

public class AuroraInterface
{
    public Task RestartDeviceManager() => PipeClient.SendAsync(AuroraProtocol.AuroraPipe, AuroraProtocol.RestartDevices);

    public Task ShutdownDeviceManager() => PipeClient.SendAsync(AuroraProtocol.AuroraPipe, AuroraProtocol.QuitDevices);

    public Task RestartAurora() => PipeClient.SendAsync(AuroraProtocol.AuroraPipe, AuroraProtocol.RestartAurora);
}
