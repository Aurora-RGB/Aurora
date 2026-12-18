using Bloody.NET;
using Common.Devices.RGBNet;
using HidSharp;
using RGB.NET.Core;
using RGB.NET.Core.Provider;

namespace AuroraDeviceManager.Devices.RGBNet.Implementations;

public sealed class BloodyRgbNetDevice : RgbNetDevice
{
    private static readonly Dictionary<LedId, int[]> MouseZones = new()
    {
        [LedId.Mouse1] = [0], [LedId.Mouse2] = [1], [LedId.Mouse3] = [2], [LedId.Mouse4] = [3],
        [LedId.Mouse5] = [4], [LedId.Mouse6] = [5], [LedId.Mouse7] = [7], [LedId.Mouse8] = [6],
        [LedId.Mouse9] = [8], [LedId.Mouse10] = [9], [LedId.Mouse11] = [12], [LedId.Mouse12] = [14],
        [LedId.Mouse13] = [13], [LedId.Mouse14] = [11, 15], [LedId.Logo] = [10]
    };

    private static readonly Dictionary<LedId, int[]> MousepadZones = Enumerable.Range(0, 10)
        .ToDictionary(index => LedId.Mousepad1 + index, index => new[] { index });

    private static readonly Dictionary<LedId, Key> KeyboardKeys = Bloody.BloodyKeyMap.KeyMap
        .Where(pair => RgbNetKeyMappings.AuroraToRgbNet.ContainsKey(pair.Key))
        .ToDictionary(pair => RgbNetKeyMappings.AuroraToRgbNet[pair.Key], pair => pair.Value);

    public override string DeviceName => "Bloody (RGB.NET)";

    protected override IRGBDeviceProvider CreateProvider() => new LocalRgbNetProvider("Bloody",
        new RGBDeviceProviderOptions { StartTimeout = StartTimeout, MinUpdateInterval = TimeSpan.FromMilliseconds(20) },
        Discover);

    private static IEnumerable<LocalDeviceDescriptor> Discover(string provider)
    {
        const int vendorId = 0x09DA;
        var devices = HidSharp.DeviceList.Local.GetHidDevices(vendorId).ToArray();
        // The keyboard library opens one supported keyboard at a time.
        var keyboard = devices.FirstOrDefault(device => device.ProductID is 0xFA10 or 0xFA44);
        if (keyboard != null)
        {
            yield return new LocalDeviceDescriptor(new DeviceId(provider, $"keyboard:{keyboard.DevicePath}"),
                RGBDeviceType.Keyboard, "Bloody", "Keyboard", "Bloody Keyboard", KeyboardKeys.Keys.ToArray(), ConnectKeyboard);
        }

        foreach (var device in devices)
        {
            var mouse = device.ProductID is 0x37EA or 0x3666 or 0x527A or 0x17B2;
            var mousepad = device.ProductID is 0xFA60 or 0x356E;
            if ((!mouse && !mousepad) || !HasFeatureReports(device))
                continue;

            var type = mouse ? RGBDeviceType.Mouse : RGBDeviceType.Mousepad;
            var zones = mouse ? MouseZones : MousepadZones;
            yield return new LocalDeviceDescriptor(new DeviceId(provider, $"path:{device.DevicePath}"), type,
                "Bloody", mouse ? "W60" : "MP-60R", mouse ? "Bloody Mouse" : "Bloody Mousepad",
                zones.Keys.ToArray(), () => ConnectPeripheral(device, zones));
        }
    }

    private static bool HasFeatureReports(HidDevice device)
    {
        try
        {
            return device.GetMaxFeatureReportLength() > 50;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static LocalDeviceConnection ConnectKeyboard()
    {
        var keyboard = BloodyKeyboard.Initialize() ?? throw new IOException("Could not open the Bloody keyboard");
        return new LocalDeviceConnection(Write, keyboard.Dispose);

        UpdateResult Write(in UpdateBatch<LedId> batch)
        {
            foreach (var update in batch.Changed)
            {
                var color = update.Color;
                keyboard.SetKeyColor(KeyboardKeys[update.Key], System.Drawing.Color.FromArgb(color.R8, color.G8, color.B8));
            }

            return keyboard.Update() ? UpdateResult.Ok : UpdateResult.Retry;
        }
    }

    private static LocalDeviceConnection ConnectPeripheral(HidDevice device, Dictionary<LedId, int[]> zones)
    {
        var stream = device.Open();
        var report = new byte[64];
        try
        {
            new byte[] { 0x07, 0x03, 0x06, 0x01 }.CopyTo(report, 0);
            stream.SetFeature(report);
            new byte[] { 0x07, 0x03, 0x06, 0x00, 0x00, 0x00, 0x00, 0x00, 0x01 }.CopyTo(report, 0);
            stream.SetFeature(report);
            Array.Clear(report);
            new byte[] { 0x07, 0x03, 0x06, 0x02 }.CopyTo(report, 0);
            return new LocalDeviceConnection(Write, stream.Dispose);
        }
        catch
        {
            stream.Dispose();
            throw;
        }

        UpdateResult Write(in UpdateBatch<LedId> batch)
        {
            foreach (var update in batch.Changed)
            {
                foreach (var zone in zones[update.Key])
                {
                    var offset = 8 + zone * 3;
                    report[offset] = update.Color.R8;
                    report[offset + 1] = update.Color.G8;
                    report[offset + 2] = update.Color.B8;
                }
            }

            stream.SetFeature(report);
            return UpdateResult.Ok;
        }
    }
}
