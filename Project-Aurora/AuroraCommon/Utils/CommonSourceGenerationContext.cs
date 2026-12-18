using System.Text.Json.Serialization;
using Common.Devices;
using Common.Devices.RGBNet;

namespace Common.Utils;

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(DeviceMappingConfig))]
[JsonSerializable(typeof(DeviceConfig))]
[JsonSerializable(typeof(DeviceCalibration))]
[JsonSerializable(typeof(CalibrationCurve))]
[JsonSerializable(typeof(ColorMatrix))]
[JsonSerializable(typeof(ColorSample))]
[JsonSerializable(typeof(SimpleColor))]
[JsonSerializable(typeof(DeviceKeys))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(long))]
[JsonSerializable(typeof(float))]
[JsonSerializable(typeof(double))]
[JsonSerializable(typeof(string))]
public partial class CommonSourceGenerationContext : JsonSerializerContext;
