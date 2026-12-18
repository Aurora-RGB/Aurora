using System.Collections.Immutable;
using RGB.NET.Core;
using RGB.NET.Core.Provider;

namespace AuroraDeviceManager.Devices.RGBNet;

internal delegate UpdateResult LocalDeviceWrite(in UpdateBatch<LedId> batch);

internal sealed record LocalDeviceConnection(LocalDeviceWrite Write, Action Close);

internal sealed record LocalDeviceDescriptor(DeviceId Id, RGBDeviceType DeviceType, string Manufacturer, string Model,
    string LegacyId, IReadOnlyList<LedId> Leds, Func<LocalDeviceConnection> Connect)
    : DeviceDescriptor(Id, DeviceType, Manufacturer, Model);

internal sealed class LocalRgbNetProvider(string name, RGBDeviceProviderOptions options,
    Func<string, IEnumerable<LocalDeviceDescriptor>> discover)
    : RGBDeviceProvider<RGBDeviceProviderOptions, LocalDeviceDescriptor>(name, options)
{
    protected override ValueTask ConnectSessionAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;
    protected override ValueTask DisconnectSessionAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;

    protected override IDeviceWatcher<LocalDeviceDescriptor> CreateWatcher() =>
        new PollingWatcher<LocalDeviceDescriptor>(
            _ => ValueTask.FromResult(discover(Name).ToImmutableArray()), Options.Watch.PollInterval);

    protected override RGBDevice CreateDevice(LocalDeviceDescriptor descriptor) =>
        new LocalRgbNetDevice(descriptor, GetDeviceName(descriptor), GetUpdateLoop(), descriptor.Connect());
}

internal sealed record LocalDeviceInfo(RGBDeviceType DeviceType, string Manufacturer, string Model, string DeviceName,
    string LegacyId) : IRGBDeviceInfo;

internal sealed class LocalRgbNetDevice(LocalDeviceDescriptor descriptor, string name, DeviceUpdateLoop loop,
    LocalDeviceConnection connection)
    : RGBDevice<LocalDeviceInfo, LedId>(descriptor.Id,
        new LocalDeviceInfo(descriptor.DeviceType, descriptor.Manufacturer, descriptor.Model, name, descriptor.LegacyId),
        new LocalRgbNetDevice.Queue(loop, connection.Write))
{
    protected override void InitializeLeds(LedCollection.Builder leds)
    {
        for (var index = 0; index < descriptor.Leds.Count; index++)
            leds.Add(descriptor.Leds[index], new Point(index * 10, 0), new Size(10, 10));
    }

    protected override bool TryResolveKey(LedId id, out LedId key)
    {
        key = id;
        return descriptor.Leds.Contains(id);
    }

    protected override void OnDisposed() => connection.Close();

    private sealed class Queue(DeviceUpdateLoop loop, LocalDeviceWrite write) : UpdateQueue<LedId>(loop)
    {
        protected override UpdateResult Update(in UpdateBatch<LedId> batch) => write(in batch);
    }
}
