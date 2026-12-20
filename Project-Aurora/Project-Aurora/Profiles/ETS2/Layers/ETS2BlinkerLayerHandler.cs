using System.Drawing;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles.ETS2.GSI;
using AuroraRgb.Settings;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Settings.Layers.Editor;
using Common.Devices;
using Newtonsoft.Json;

namespace AuroraRgb.Profiles.ETS2.Layers;

public partial class Ets2BlinkerLayerHandlerProperties : LayerHandlerProperties2Color {

    [JsonProperty("_BlinkerOffColor")]
    [LayerProperty]
    public partial Color BlinkerOffColor { get; set; }

    [JsonProperty("_BlinkerOnColor")]
    [LayerProperty]
    public partial Color BlinkerOnColor { get; set; }

    [JsonProperty("_LeftBlinkerSequence")]
    [LayerProperty(NewFallback = true)]
    public partial KeySequence LeftBlinkerSequence { get; set; }

    [JsonProperty("_RightBlinkerSequence")]
    [LayerProperty(NewFallback = true)]
    public partial KeySequence RightBlinkerSequence { get; set; }

    public override void Default() {
        base.Default();

        _leftBlinkerSequence = new KeySequence([DeviceKeys.F1, DeviceKeys.F2, DeviceKeys.F3, DeviceKeys.F4]);
        _rightBlinkerSequence = new KeySequence([DeviceKeys.F9, DeviceKeys.F10, DeviceKeys.F11, DeviceKeys.F12]);
        _blinkerOffColor = Color.Empty;
        _blinkerOnColor = Color.FromArgb(255, 127, 0);
    }
}

public class ETS2BlinkerLayerHandler() : LayerHandler<Ets2BlinkerLayerHandlerProperties>("Ets2BlinkerLayerHandler"), ILayerEditorSource {
    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            LayerEditorField.For("Blinker On Color", (Ets2BlinkerLayerHandlerProperties properties) => properties.BlinkerOnColor),
            LayerEditorField.For("Blinker Off Color", (Ets2BlinkerLayerHandlerProperties properties) => properties.BlinkerOffColor)),
        new LayerEditorColumn(
            LayerEditorField.For("Left Blinker Keys", (Ets2BlinkerLayerHandlerProperties properties) => properties.LeftBlinkerSequence)
                with { RecordingTag = "ETS2 - Left Blinker" }),
        new LayerEditorColumn(
            LayerEditorField.For("Right Blinker Keys", (Ets2BlinkerLayerHandlerProperties properties) => properties.RightBlinkerSequence)
                with { RecordingTag = "ETS2 - Right Blinker" }));

    public LayerEditorDefinition GetEditorDefinition() => Definition;

    public override EffectLayer Render(IGameState gamestate) {
        if (gamestate is not GameState_ETS2 stateEts2) return EmptyLayer.Instance;
        // Left blinker
        var trgColor = stateEts2.Truck.blinkerLeftOn ? Properties.BlinkerOnColor : Properties.BlinkerOffColor;
        EffectLayer.Set(Properties.LeftBlinkerSequence, trgColor);

        // Right blinker
        trgColor = stateEts2.Truck.blinkerRightOn ? Properties.BlinkerOnColor : Properties.BlinkerOffColor;
        EffectLayer.Set(Properties.RightBlinkerSequence, trgColor);
        return EffectLayer;
    }
}
