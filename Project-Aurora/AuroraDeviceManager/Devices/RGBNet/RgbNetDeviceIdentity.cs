using System.Security.Cryptography;
using System.Text;
using RGB.NET.Core;
using RGB.NET.Devices.Corsair;
using RGB.NET.Devices.Nanoleaf;
using RGB.NET.Devices.OpenRGB;

namespace AuroraDeviceManager.Devices.RGBNet;

internal sealed class RgbNetDeviceIdentity(IRGBDevice device)
{
    public IRGBDevice Device { get; } = device;

    // Keep hardware identifiers out of the config and the line-based IPC protocol.
    public string Id { get; } = $"RGB.NET:{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(device.Id.ToString())))}";
    public string LegacyCandidate { get; } = GetLegacyId(device.DeviceInfo);
    public string? LegacyId { get; set; }
    public Dictionary<LedId, LedId>? LegacyLedIds { get; set; }

    private static string GetLegacyId(IRGBDeviceInfo info)
    {
        if (info is LocalDeviceInfo local)
            return local.LegacyId;

        var name = $"{info.Manufacturer} {info.Model}";
        if (info is OpenRGBDeviceInfo openRgb)
        {
            var split = openRgb.Segment ?? openRgb.Zone;
            if (!string.IsNullOrWhiteSpace(split) && name.EndsWith(" " + split.Trim(), StringComparison.Ordinal))
            {
                name = name[..^(split.Trim().Length + 1)];
            }

            var serialOrLocation = string.IsNullOrWhiteSpace(openRgb.Serial) ? openRgb.Location : openRgb.Serial;
            if (!string.IsNullOrWhiteSpace(serialOrLocation))
            {
                return $"{name} #{LegacyHash(serialOrLocation)}" + (split is null ? "" : $" {split}");
            }
        }

        if (info is CorsairRGBDeviceInfo corsair && corsair.DeviceId.Length != 0)
        {
            var offset = corsair.ChannelDeviceType != null ? $" {corsair.LedOffset}" : "";
            return $"{name} #{LegacyHash(corsair.DeviceId)}{offset}";
        }

        if (info is NanoleafRGBDeviceInfo nanoleaf && nanoleaf.SerialNumber is { Length: > 0 } serial)
        {
            // OpenRGB's Nanoleaf driver used the same serial and controller name.
            return $"{name} #{LegacyHash(serial)}";
        }

        return name;
    }

    private static string LegacyHash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)).AsSpan(0, 4));
}
