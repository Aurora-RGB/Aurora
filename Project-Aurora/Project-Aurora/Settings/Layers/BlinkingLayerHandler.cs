using System;
using System.Drawing;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Settings.Overrides;
using AuroraRgb.Utils;
using Common.Utils;
using Newtonsoft.Json;

namespace AuroraRgb.Settings.Layers;

public partial class BlinkingLayerHandlerProperties : LayerHandlerProperties2Color
{
    [JsonIgnore]
    private bool? _randomPrimaryColor;

    [JsonProperty("_RandomPrimaryColor")]
    [LayerProperty]
    public partial bool RandomPrimaryColor { get; set; }

    [JsonIgnore]
    private bool? _randomSecondaryColor;

    [JsonProperty("_RandomSecondaryColor")]
    [LayerProperty]
    public partial bool RandomSecondaryColor { get; set; }

    [JsonIgnore]
    private float? _effectSpeed;

    [JsonProperty("_EffectSpeed")]
    [LogicOverridable("Effect Speed")] 
    [LayerProperty]
    public partial float EffectSpeed { get; set; }

    public override void Default()
    {
        base.Default();
        _randomPrimaryColor = false;
        _randomSecondaryColor = false;
        _effectSpeed = 1.0f;
    }
}

public class BlinkingLayerHandler() : LayerHandler<BlinkingLayerHandlerProperties>("Blinking Layer"), ILayerEditorSource
{

    private Color _currentPrimaryColor = Color.Transparent;
    private Color _currentSecondaryColor = Color.Transparent;

    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            new LayerEditorPanel("Colors",
                LayerEditorField.For("Primary Color", (BlinkingLayerHandlerProperties properties) => properties.StoredPrimaryColor)
                    with { EnabledWhen = new(nameof(BlinkingLayerHandlerProperties.RandomPrimaryColor), false) },
                LayerEditorField.For("Use a random primary color", (BlinkingLayerHandlerProperties properties) => properties.RandomPrimaryColor),
                LayerEditorField.For("Secondary Color", (BlinkingLayerHandlerProperties properties) => properties.SecondaryColor)
                    with { EnabledWhen = new(nameof(BlinkingLayerHandlerProperties.RandomSecondaryColor), false) },
                LayerEditorField.For("Use a random secondary color", (BlinkingLayerHandlerProperties properties) => properties.RandomSecondaryColor)),
            LayerEditorField.For("Effect Speed", (BlinkingLayerHandlerProperties properties) => properties.EffectSpeed)
                with { Number = new(Minimum: 1, Step: 0.1) }),
        new LayerEditorColumn(
            LayerEditorField.For("Affected Keys", (BlinkingLayerHandlerProperties properties) => properties.StoredSequence)
                with { RecordingTag = "Blinking Layer" }));

    public LayerEditorDefinition GetEditorDefinition() => Definition;

    public override EffectLayer Render(IGameState gamestate)
    {
        var currentSine = Math.Round(Math.Pow(Math.Sin(Time.GetMillisecondsSinceEpoch() % 10000L / 10000.0d * 2 * Math.PI * Properties.EffectSpeed), 2));

        if (Properties.RandomSecondaryColor && currentSine == 0.0f)
            _currentSecondaryColor = CommonColorUtils.GenerateRandomColor();
        else if(!Properties.RandomSecondaryColor)
            _currentSecondaryColor = Properties.SecondaryColor;

        if (Properties.RandomPrimaryColor && currentSine >= 0.99f)
            _currentPrimaryColor = CommonColorUtils.GenerateRandomColor();
        else if (!Properties.RandomPrimaryColor)
            _currentPrimaryColor = Properties.PrimaryColor;

        EffectLayer.Clear();
        EffectLayer.Set(Properties.Sequence, CommonColorUtils.BlendColors(_currentPrimaryColor, _currentSecondaryColor, currentSine));

        return EffectLayer;
    }
}
