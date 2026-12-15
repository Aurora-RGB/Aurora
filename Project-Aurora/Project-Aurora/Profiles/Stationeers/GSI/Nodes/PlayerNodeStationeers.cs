using System.Text.Json.Serialization;

namespace AuroraRgb.Profiles.Stationeers.GSI.Nodes;

public class PlayerNodeStationeers
{
    public static readonly PlayerNodeStationeers Default = new();

    [JsonPropertyName("oxygentanklevel")]
    public int OxygenTankLevel { get; set; }
    [JsonPropertyName("oxygentankcapacity")]
    public int OxygenTankCapacity { get; set; }

    [JsonPropertyName("wastetanklevel")]
    public int WasteTankLevel { get; set; }
    [JsonPropertyName("wastetankcapacity")]
    public int WasteTankCapacity { get; set; }

    [JsonPropertyName("fueltanklevel")]
    public int FuelTankLevel { get; set; }
    [JsonPropertyName("fueltankcapacity")]
    public int FuelTankCapacity { get; set; }

    public int Battery { get; set; }
    public int Temperature { get; set; } 
    public int Health { get; set; }
    public int Food { get; set; }
    public int Water { get; set; }
    public int Pressure { get; set; }

    [JsonPropertyName("visorclosed")]
    public bool VisorClosed {  get; set; }
    [JsonPropertyName("visoropening")]
    public bool VisorOpening { get; set; }
    [JsonPropertyName("visorclosing")]
    public bool VisorClosing { get; set; }
}
