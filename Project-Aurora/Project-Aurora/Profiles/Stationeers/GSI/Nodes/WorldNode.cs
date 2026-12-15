using System.Text.Json.Serialization;

namespace AuroraRgb.Profiles.Stationeers.GSI.Nodes;

public class WorldNode
{
    public static readonly WorldNode Default = new();

    public string Planet { get; set; } = string.Empty;
    [JsonPropertyName("timeofday")]
    public float TimeOfDay { get; set; }
    [JsonPropertyName("planetpressure")]
    public int PlanetPressure { get; set; }
    [JsonPropertyName("planettemperature")]
    public int PlanetTemperature { get; set; } 
}
