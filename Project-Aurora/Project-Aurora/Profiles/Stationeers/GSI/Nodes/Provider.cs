using System.Text.Json.Serialization;

namespace AuroraRgb.Profiles.Stationeers.GSI.Nodes;

public class Provider
{
    public static readonly Provider Default = new();

    public string Name { get; set; } = string.Empty;
    [JsonPropertyName("appid")]
    public int AppID { get; set; }
}
