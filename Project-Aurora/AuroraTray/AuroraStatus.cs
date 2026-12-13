using System.Runtime.InteropServices;
using Aurora.Ipc;

namespace AuroraTray;

internal readonly record struct ComponentStatus(uint ProcessId, bool PipeReady)
{
    internal bool Running => ProcessId != 0;
    internal string Description => !Running ? "Stopped" : PipeReady ? "Running, pipe ready" : "Running, pipe unavailable";
}

internal sealed record AuroraStatus(ComponentStatus Aurora, ComponentStatus Devices);

internal readonly record struct AuroraProcesses(uint Aurora, uint Devices)
{
    private const string AuroraExe = AuroraProtocol.AuroraProcess + ".exe";
    private const string DevicesExe = AuroraProtocol.DevicesProcess + ".exe";

    internal bool AnyRunning => Aurora != 0 || Devices != 0;

    internal static unsafe AuroraProcesses? Find()
    {
        const uint snapshotProcesses = 2;
        using var snapshot = Native.CreateToolhelp32Snapshot(snapshotProcesses, 0);
        var entry = new Native.ProcessEntry { Size = (uint)sizeof(Native.ProcessEntry) };
        if (snapshot.IsInvalid || Native.Process32First(snapshot, ref entry) == 0)
        {
            return null;
        }

        uint aurora = 0, devices = 0;
        do
        {
            var name = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(entry.ExeFile);
            var isAurora = name.Equals(AuroraExe, StringComparison.OrdinalIgnoreCase);
            if (!isAurora && !name.Equals(DevicesExe, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (Native.ProcessIdToSessionId(entry.Id, out var session) == 0 || session != TrayIntegration.SessionId)
            {
                continue;
            }

            if (isAurora)
                aurora = entry.Id;
            else
                devices = entry.Id;
        }
        while ((aurora == 0 || devices == 0) && Native.Process32Next(snapshot, ref entry) != 0);

        return new AuroraProcesses(aurora, devices);
    }

    internal AuroraStatus ReadStatus() => new(ReadComponent(Aurora, AuroraProtocol.AuroraPipe),
        ReadComponent(Devices, AuroraProtocol.DevicesPipe));

    private static ComponentStatus ReadComponent(uint pid, string pipe)
    {
        // Check for a listening instance without connecting or consuming an instance.
        return new ComponentStatus(pid, pid != 0 && Native.WaitNamedPipe(@"\\.\pipe\" + pipe, 1) != 0);
    }
}
