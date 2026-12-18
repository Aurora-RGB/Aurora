using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Common.Utils;
using RGB.NET.Core;

namespace Common.Devices.RGBNet;

public class DeviceMappingConfig
{
    private static readonly Lazy<DeviceMappingConfig> ConfigLoader = new(LoadConfig, LazyThreadSafetyMode.ExecutionAndPublication);
    public static DeviceMappingConfig Config => ConfigLoader.Value;

    [JsonIgnore]
    private static readonly string ConfigPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Aurora", "DeviceMappings.json");

    [JsonPropertyName("d")]
    public List<DeviceRemap> Devices { get; } = [];

    private readonly Lock _sync = new();

    private DeviceMappingConfig()
    {
    }

    [JsonConstructor]
    public DeviceMappingConfig(List<DeviceRemap> devices)
    {
        Devices = devices;
    }

    private static DeviceMappingConfig LoadConfig()
    {
        if (!File.Exists(ConfigPath))
        {
            return new DeviceMappingConfig();
        }

        var json = File.ReadAllText(ConfigPath);

        var deviceMappingConfig = JsonSerializer.Deserialize(json, CommonSourceGenerationContext.Default.DeviceMappingConfig);
        return deviceMappingConfig ?? new DeviceMappingConfig();
    }

    public void SaveConfig()
    {
        var content = JsonSerializer.Serialize(this, CommonSourceGenerationContext.Default.DeviceMappingConfig);

        Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath) ?? throw new InvalidOperationException());
        File.WriteAllText(ConfigPath, content, Encoding.UTF8);
    }

    public DeviceRemap? Find(string deviceId)
    {
        lock (_sync)
            return Devices.Find(device => device.Name == deviceId);
    }

    public DeviceRemap GetOrMigrate(string deviceId, string? legacyId, Dictionary<LedId, LedId>? legacyLedIds)
    {
        lock (_sync)
        {
            var mapping = Find(deviceId);
            if (mapping != null)
                return mapping;

            var legacy = legacyId == null ? null : Find(legacyId);
            var migrated = new DeviceRemap(deviceId);
            if (legacy != null)
            {
                foreach (var (led, key) in legacy.KeyMapper)
                {
                    if (legacyLedIds == null)
                        migrated.KeyMapper[led] = key;
                    else if (legacyLedIds.TryGetValue(led, out var newLed))
                        migrated.KeyMapper[newLed] = key;
                }
            }

            Devices.Add(migrated);
            return migrated;
        }
    }
}
