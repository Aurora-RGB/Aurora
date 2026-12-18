using System.Drawing;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles.EliteDangerous.GSI;
using AuroraRgb.Profiles.EliteDangerous.GSI.Nodes;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Settings.Layers.Editor;
using Newtonsoft.Json;

namespace AuroraRgb.Profiles.EliteDangerous.Layers;

public partial class EliteDangerousBackgroundHandlerProperties : LayerHandlerProperties2Color
{
    private Color? _combatModeColor;

    [JsonProperty("_CombatModeColor")]
    public Color CombatModeColor
    {
        get => Logic?._CombatModeColor ?? _combatModeColor ?? Color.Empty;
        set => _combatModeColor = value;
    }

    private Color? _discoveryModeColor;

    [JsonProperty("_DiscoveryModeColor")]
    public Color DiscoveryModeColor
    {
        get => Logic?._DiscoveryModeColor ?? _discoveryModeColor ?? Color.Empty;
        set => _discoveryModeColor = value;
    }

    public override void Default()
    {
        base.Default();
        _combatModeColor = Color.FromArgb(61, 19, 0);
        _discoveryModeColor = Color.FromArgb(0, 38, 61);
    }
}
public class EliteDangerousBackgroundLayerHandler() : LayerHandler<EliteDangerousBackgroundHandlerProperties>("Elite: Dangerous - Background"), ILayerEditorSource
{
    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            LayerEditorField.For("Combat Mode", (EliteDangerousBackgroundHandlerProperties properties) => properties.CombatModeColor),
            LayerEditorField.For("Discovery Mode", (EliteDangerousBackgroundHandlerProperties properties) => properties.DiscoveryModeColor)));

    public LayerEditorDefinition GetEditorDefinition() => Definition;

    public override EffectLayer Render(IGameState state)
    {
        if (state is not GameState_EliteDangerous gameState) return EmptyLayer.Instance;

        var color = gameState.Status.IsFlagSet(Flag.HUD_DISCOVERY_MODE) ? Properties.DiscoveryModeColor : Properties.CombatModeColor;
        EffectLayer.FillOver(color);

        return EffectLayer;
    }
}
