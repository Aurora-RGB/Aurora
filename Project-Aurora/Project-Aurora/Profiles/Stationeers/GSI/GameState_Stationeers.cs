using System.Text.Json.Serialization;
using AuroraRgb.Profiles.Stationeers.GSI.Nodes;

namespace AuroraRgb.Profiles.Stationeers.GSI;

public partial class GameStateStationeers : GameState
{
    public static readonly GameStateStationeers Default = new();
    public Provider Provider { get; set; } = new();

    [JsonPropertyName("gamestate")]
    public GameStateNode GameState { get; set; } = new();

    public PlayerNodeStationeers Player { get; set; } = new();
    public WorldNode World { get; set; } = new();
}
