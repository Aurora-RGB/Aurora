using System.Text.Json.Serialization;
using Common.Devices;
using AuroraDeviceManager.Devices.SteelSeries;
using Common.Devices.RGBNet;

namespace AuroraDeviceManager.Utils;

[JsonSourceGenerationOptions(WriteIndented = false)]
[JsonSerializable(typeof(DeviceConfig))]
[JsonSerializable(typeof(CurrentDevices))]
[JsonSerializable(typeof(DeviceMappingConfig))]
[JsonSerializable(typeof(DeviceCalibration))]
[JsonSerializable(typeof(CalibrationCurve))]
[JsonSerializable(typeof(ColorMatrix))]
[JsonSerializable(typeof(ColorSample))]
[JsonSerializable(typeof(VariableRegistryItem))]
[JsonSerializable(typeof(SSECorePropsJSON))]
[JsonSerializable(typeof(GameSensePayloadLISPHandlerJSON))]
[JsonSerializable(typeof(GameSensePayloadHeartbeatJSON))]
[JsonSerializable(typeof(GameSensePayloadGameDataJSON))]
[JsonSerializable(typeof(GameSensePayloadPeripheryColorEventJSON))]
[JsonSerializable(typeof(List<byte>))]
public partial class SourceGenerationContext : JsonSerializerContext;