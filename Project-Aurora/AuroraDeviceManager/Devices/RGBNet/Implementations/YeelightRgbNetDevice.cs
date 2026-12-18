using System.Net;
using AuroraDeviceManager.Devices.YeeLight;
using Common;
using Common.Devices;
using RGB.NET.Core;
using RGB.NET.Core.Provider;
using YeeLightAPI.YeeLightDeviceLocator;

namespace AuroraDeviceManager.Devices.RGBNet.Implementations;

public sealed class YeelightRgbNetDevice : RgbNetDevice
{
    public override string DeviceName => "Yeelight (RGB.NET)";

    protected override IRGBDeviceProvider CreateProvider()
    {
        var variables = Global.DeviceConfig.VarRegistry;
        var discover = variables.GetVariable<bool>($"{DeviceName}_auto_discovery");
        var musicOnly = variables.GetVariable<bool>($"{DeviceName}_music_mode_only");
        var addresses = variables.GetString($"{DeviceName}_IP");
        return new LocalRgbNetProvider("Yeelight", new RGBDeviceProviderOptions
        {
            StartTimeout = StartTimeout,
            MinUpdateInterval = TimeSpan.FromMilliseconds(musicOnly ? 50 : 400),
            Watch = new DeviceWatchOptions { PollInterval = TimeSpan.FromSeconds(10) }
        }, Enumerate);

        IEnumerable<LocalDeviceDescriptor> Enumerate(string provider)
        {
            var ips = discover
                ? DeviceLocator.DiscoverDevices(1500, 1).Select(light => light.GetLightIPAddressAndPort().ipAddress)
                : addresses.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(IPAddress.Parse);
            return ips.Distinct().Select(ip => new LocalDeviceDescriptor(new DeviceId(provider, $"address:{ip}"),
                RGBDeviceType.LedStripe, "Yeelight", ip.ToString(), $"Yeelight: {ip}", [LedId.Custom1],
                () => Connect(ip, musicOnly)));
        }
    }

    private static LocalDeviceConnection Connect(IPAddress address, bool musicOnly)
    {
        var light = new YeeLightAPI.YeeLightDevice(address);
        try
        {
            if (!YeeLightConnector.ConnectLight(light, musicOnly, connectionTries: 25).GetAwaiter().GetResult())
                throw new IOException($"Could not connect to Yeelight {address}");

            var state = YeeLightStateBuilder.Build([light], 5);
            return new LocalDeviceConnection(Write, () => light.CloseConnection());

            UpdateResult Write(in UpdateBatch<LedId> batch)
            {
                if (!light.IsConnected())
                    return UpdateResult.DeviceGone;

                foreach (var update in batch.Changed)
                {
                    var color = update.Color;
                    state = state.Update(SimpleColor.FromRgba(color.R8, color.G8, color.B8));
                }

                return UpdateResult.Ok;
            }
        }
        catch
        {
            light.CloseConnection();
            throw;
        }
    }

    protected override void RegisterVariables(VariableRegistry variableRegistry)
    {
        base.RegisterVariables(variableRegistry);
        variableRegistry.Register($"{DeviceName}_IP", "", "YeeLight IP(s)",
            null, null, "Comma separated IP addresses.");
        variableRegistry.Register($"{DeviceName}_auto_discovery", true, "Auto-discovery",
            null, null, "Enable this to discover lights automatically.");
        variableRegistry.Register($"{DeviceName}_music_mode_only", true, "Music Mode Only",
            null, null, "Require music mode for lower latency.");
    }
}
