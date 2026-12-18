using System;
using AuroraRgb.Bitmaps.GdiPlus;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Settings.Overrides;
using AuroraRgb.Utils;
using Common.Utils;
using Newtonsoft.Json;

namespace AuroraRgb.Settings.Layers;

public partial class GradientLayerHandlerProperties : LayerHandlerProperties2Color
{
    private LayerEffectConfig? _gradientConfig;

    [LogicOverridable("Gradient")]
    [JsonProperty("_GradientConfig")]
    public LayerEffectConfig GradientConfig
    {
        get => Logic?._gradientConfig ?? (_gradientConfig ??= DefaultGradientConfig());
        set => _gradientConfig = value;
    }

    public override void Default()
    {
        base.Default();
        _gradientConfig = DefaultGradientConfig();
    }

    private static LayerEffectConfig DefaultGradientConfig()
    {
        return new LayerEffectConfig(CommonColorUtils.GenerateRandomColor(), CommonColorUtils.GenerateRandomColor()) { AnimationType = AnimationType.None };
    }
}

[LogicOverrideIgnoreProperty("_PrimaryColor")]
[LogicOverrideIgnoreProperty("SecondaryColor")]
public class GradientLayerHandler : LayerHandler<GradientLayerHandlerProperties, BitmapEffectLayer>, ILayerEditorSource
{
    private readonly BitmapEffectLayer _tempLayerWrapped = new("GradientLayer - Colors", true);
    private readonly Action<GdiBitmap> _gradientRenderFunc;

    public GradientLayerHandler(): base("GradientLayer")
    {
        Properties.PropertyChanged += PropertiesChanged;
        _gradientRenderFunc = g =>
        {
            g.DrawRectangle(_tempLayerWrapped);
        };
    }

    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            LayerEditorField.For("Gradient", (GradientLayerHandlerProperties properties) => properties.GradientConfig.Brush)
                with { GradientPresets = true },
            LayerEditorField.For("Wave Size (%)", (GradientLayerHandlerProperties properties) => properties.GradientConfig.GradientSize)
                with { Number = new(0, 100, 0.25) { Slider = true, Format = "{0:0.##} %" } },
            LayerEditorField.For("Effect Speed", (GradientLayerHandlerProperties properties) => properties.GradientConfig.Speed)
                with { Number = new(1, 10, 0.25) { Slider = true, Format = "x {0:0.##}" } },
            LayerEditorField.For("Effect Angle (degrees)", (GradientLayerHandlerProperties properties) => properties.GradientConfig.Angle)
                with { Number = new(-360, 360, 1) { WholeNumbers = true } },
            LayerEditorField.For("Animation Type", (GradientLayerHandlerProperties properties) => properties.GradientConfig.AnimationType),
            LayerEditorField.For("Reverse animation direction", (GradientLayerHandlerProperties properties) => properties.GradientConfig.AnimationReverse)),
        new LayerEditorColumn(
            LayerEditorField.For("Affected Keys", (GradientLayerHandlerProperties properties) => properties._Sequence)
                with { RecordingTag = "SolidColorLayer" }));

    public LayerEditorDefinition GetEditorDefinition() => Definition;
    public override EffectLayer Render(IGameState gameState)
    {
        if (Invalidated)
        {
            EffectLayer.Clear();
            Invalidated = false;
        }
        //If Wave Size 0 Gradiant Stop Moving Animation
        if (Properties.GradientConfig.GradientSize == 0)
        {
            Properties.GradientConfig.ShiftAmount += (Time.GetMillisecondsSinceEpoch() - Properties.GradientConfig.LastEffectCall) / 1000.0f * 5.0f * Properties.GradientConfig.Speed;
            Properties.GradientConfig.ShiftAmount %= Effects.Canvas.BiggestSize;
            Properties.GradientConfig.LastEffectCall = Time.GetMillisecondsSinceEpoch();

            var selectedColor = Properties.GradientConfig.Brush.GetColorSpectrum().GetColorAt(Properties.GradientConfig.ShiftAmount, Effects.Canvas.BiggestSize);

            EffectLayer.Set(Properties.Sequence, selectedColor);
        }
        else
        {
            _tempLayerWrapped.DrawGradient(LayerEffects.GradientShift_Custom_Angle, Properties.GradientConfig);
            EffectLayer.Clear();
            EffectLayer.DrawTransformed(
                Properties.Sequence,
                _gradientRenderFunc
            );
        }
        return EffectLayer;
    }

    public override void Dispose()
    {
        Properties.PropertyChanged -= PropertiesChanged;
        base.Dispose();
    }
}
