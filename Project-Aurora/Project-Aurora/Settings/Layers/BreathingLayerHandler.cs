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

public partial class BreathingLayerHandlerProperties : LayerHandlerProperties2Color
{
    [JsonProperty("_RandomPrimaryColor")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(RandomPrimaryColor))]
    public partial bool? StoredRandomPrimaryColor { get; set; }

    [JsonIgnore]
    public bool RandomPrimaryColor => Logic?.RandomPrimaryColor ?? StoredRandomPrimaryColor ?? false;

    [JsonProperty("_RandomSecondaryColor")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(RandomSecondaryColor))]
    public partial bool? StoredRandomSecondaryColor { get; set; }

    [JsonIgnore]
    public bool RandomSecondaryColor => Logic?.RandomSecondaryColor ?? StoredRandomSecondaryColor ?? false;


    [JsonProperty("_EffectSpeed")]
    [LogicOverridable("Effect Speed")]
    [LayerProperty]
    public partial double EffectSpeed { get; set; }

    [LogicOverridable]
    [LayerProperty(CurveFunction.SineSquared)]
    public partial CurveFunction CurveFunction { get; set; }

    public override void Default()
    {
        base.Default();
        StoredRandomPrimaryColor = false;
        StoredRandomSecondaryColor = false;
        _effectSpeed = 1.0f;
    }
}

public class BreathingLayerHandler() : LayerHandler<BreathingLayerHandlerProperties>("Breathing Layer"), ILayerEditorSource
{
    private Color _currentPrimaryColor = Color.Transparent;
    private Color _currentSecondaryColor = Color.Transparent;

    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            LayerEditorField.For("Primary Color", (BreathingLayerHandlerProperties properties) => properties.StoredPrimaryColor),
            LayerEditorField.For("Use a random primary color", (BreathingLayerHandlerProperties properties) => properties.StoredRandomPrimaryColor),
            LayerEditorField.For("Secondary Color", (BreathingLayerHandlerProperties properties) => properties.SecondaryColor),
            LayerEditorField.For("Use a random secondary color", (BreathingLayerHandlerProperties properties) => properties.StoredRandomSecondaryColor),
            LayerEditorField.For("Effect Speed", (BreathingLayerHandlerProperties properties) => properties.EffectSpeed)
                with { Number = new(1, null, 0.1) },
            LayerEditorField.For("Smoothing", (BreathingLayerHandlerProperties properties) => properties.CurveFunction),
            new LayerEditorLink("Curve Graphs", new Uri("https://www.desmos.com/calculator/yxhba9jczx"))),
        new LayerEditorColumn(
            LayerEditorField.For("Affected Keys", (BreathingLayerHandlerProperties properties) => properties.StoredSequence)
                with { RecordingTag = "Breathing Layer" }));

    public LayerEditorDefinition GetEditorDefinition() => Definition;

    public override EffectLayer Render(IGameState gameState)
    {
        var seconds = (DateTime.UtcNow - DateTime.UnixEpoch).TotalSeconds * Properties.EffectSpeed;

        // https://www.desmos.com/calculator/yxhba9jczx
        var x = seconds % 10 < 5 ? IncreasingFunc(seconds) : DecreasingFunc(seconds);

        var smoothed = CurveFunctions.Functions[Properties.CurveFunction](x);

        if (smoothed <= 0.0025f * Properties.EffectSpeed && Properties.RandomSecondaryColor)
            _currentSecondaryColor = CommonColorUtils.GenerateRandomColor();
        else if (!Properties.RandomSecondaryColor)
            _currentSecondaryColor = Properties.SecondaryColor;

        if (smoothed >= 1.0f - 0.0025f * Properties.EffectSpeed && Properties.RandomPrimaryColor)
            _currentPrimaryColor = CommonColorUtils.GenerateRandomColor();
        else if (!Properties.RandomPrimaryColor)
            _currentPrimaryColor = Properties.PrimaryColor;

        EffectLayer.Clear();
        EffectLayer.Set(Properties.Sequence, CommonColorUtils.BlendColors(_currentPrimaryColor, _currentSecondaryColor, smoothed));

        return EffectLayer;
    }

    private static double IncreasingFunc(double x)
    {
        return x/5 - Math.Floor(x/5);
    }

    private static double DecreasingFunc(double x)
    {
        return -x/5 + 1 + Math.Floor(x/5);
    }
}
