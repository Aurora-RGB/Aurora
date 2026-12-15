using System.Text.Json.Serialization;

namespace AuroraRgb.Profiles.CSGO.GSI.Nodes;

public class PreviousState
{
    /// <summary>
    /// Information about the current round
    /// </summary>
    [JsonPropertyName("round")]
    public RoundNode Round { get; set; } = new();

    [JsonPropertyName("player")]
    public PlayerNode Player { get; set; } = new();
}
