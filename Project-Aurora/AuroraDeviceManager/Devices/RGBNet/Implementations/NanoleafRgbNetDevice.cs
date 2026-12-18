using System.Text.Json;
using Common.Devices;
using Common.Devices.RGBNet;
using RGB.NET.Core;
using RGB.NET.Devices.Nanoleaf;

namespace AuroraDeviceManager.Devices.RGBNet.Implementations;

public sealed class NanoleafRgbNetDevice : RgbNetDevice
{
    private List<NanoleafDeviceDefinition> _definitions = [];
    private Dictionary<string, Dictionary<LedId, LedId>> _legacyLayouts = new(StringComparer.OrdinalIgnoreCase);

    public override string DeviceName => "Nanoleaf (RGB.NET)";

    protected override DeviceKeys GetDefaultKey(LedId led) => DeviceKeys.Peripheral_Logo;

    protected override IRGBDeviceProvider CreateProvider() =>
        new NanoleafDeviceProvider(new NanoleafDeviceProviderOptions
        {
            StartTimeout = StartTimeout,
            DeviceDefinitions = _definitions
        });

    protected override async Task PrepareProvider(CancellationToken cancellationToken)
    {
        _definitions = ReadDefinitions();
        _legacyLayouts.Clear();
        if (!DeviceMappingConfig.Config.Devices.Any(mapping => mapping.Name.StartsWith("Nanoleaf ", StringComparison.Ordinal)))
            return;

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var layouts = await Task.WhenAll(_definitions.Select(async definition =>
            (definition.Address, Leds: await ReadLegacyLayout(http, definition, cancellationToken))));
        foreach (var (address, leds) in layouts)
            _legacyLayouts[address] = leds;
    }

    protected override Dictionary<LedId, LedId> GetLegacyLedIds(IRGBDevice device) =>
        device.DeviceInfo is NanoleafRGBDeviceInfo info && _legacyLayouts.TryGetValue(info.Address, out var leds)
            ? leds
            : [];

    private static async Task<Dictionary<LedId, LedId>> ReadLegacyLayout(HttpClient http,
        NanoleafDeviceDefinition definition, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate($"http://{definition.Address}", UriKind.Absolute, out var host))
            return [];

        var uri = new UriBuilder(host)
        {
            Port = host.IsDefaultPort ? 16021 : host.Port,
            Path = $"/api/v1/{Uri.EscapeDataString(definition.AuthToken)}"
        };
        try
        {
            await using var stream = await http.GetStreamAsync(uri.Uri, cancellationToken);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var rawPositions = json.RootElement.GetProperty("panelLayout").GetProperty("layout").GetProperty("positionData");
            var legacyPositions = rawPositions.EnumerateArray().Select((panel, index) => (
                Panel: panel.GetProperty("panelId").GetInt32(),
                Shape: panel.TryGetProperty("shapeType", out var shape) ? shape.GetInt32() : 0,
                Led: LedId.Custom1 + index));

            // OpenRGB used the API's order and included controllers. RGB.NET sorts lighting panels by ID.
            return legacyPositions.OrderBy(position => position.Panel)
                .DistinctBy(position => position.Panel)
                .Where(position => position.Panel is >= 0 and <= ushort.MaxValue &&
                                   position.Shape is not (1 or 12 or 16 or 19 or 20))
                .Take(LedId.Custom1024 - LedId.Custom1 + 1)
                .Select((position, index) => (position.Led, NewLed: LedId.Custom1 + index))
                .ToDictionary(position => position.Led, position => position.NewLed);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException or
                                  JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
        {
            return [];
        }
    }

    private static List<NanoleafDeviceDefinition> ReadDefinitions()
    {
        var localPath = Path.Combine(Global.AppDataDirectory, "Nanoleaf.json");
        var openRgbPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "OpenRGB", "OpenRGB.json");
        try
        {
            if (File.Exists(localPath))
            {
                using var settings = JsonDocument.Parse(File.ReadAllText(localPath));
                var devices = new List<NanoleafDeviceDefinition>();
                foreach (var entry in settings.RootElement.EnumerateArray())
                {
                    var address = entry.GetProperty("address").GetString();
                    var token = entry.GetProperty("token").GetString();
                    if (!string.IsNullOrWhiteSpace(address) && !string.IsNullOrWhiteSpace(token))
                        devices.Add(new NanoleafDeviceDefinition(address, token));
                }

                return devices;
            }

            if (File.Exists(openRgbPath))
            {
                using var settings = JsonDocument.Parse(File.ReadAllText(openRgbPath));
                if (settings.RootElement.TryGetProperty("NanoleafDevices", out var nanoleaf) &&
                    nanoleaf.TryGetProperty("devices", out var devices) && devices.ValueKind == JsonValueKind.Object)
                {
                    return devices.EnumerateObject()
                        .Select(entry => entry.Value)
                        .Where(entry => entry.TryGetProperty("auth_token", out var token) &&
                                        token.ValueKind == JsonValueKind.String &&
                                        !string.IsNullOrWhiteSpace(token.GetString()))
                        .Select(entry => new NanoleafDeviceDefinition(
                            $"{entry.GetProperty("ip").GetString()}:{entry.GetProperty("port").GetInt32()}",
                            entry.GetProperty("auth_token").GetString()!))
                        .ToList();
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or
                                  InvalidOperationException or KeyNotFoundException or FormatException)
        {
            Global.Logger.Warning("Could not read the Nanoleaf settings ({ErrorType})", e.GetType().Name);
        }

        return [];
    }
}
