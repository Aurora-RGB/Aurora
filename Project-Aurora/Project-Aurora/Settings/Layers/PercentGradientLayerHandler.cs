using System.Globalization;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Settings.Overrides;
using Newtonsoft.Json;

namespace AuroraRgb.Settings.Layers;

public partial class PercentGradientLayerHandlerProperties : PercentLayerHandlerProperties
{

    [JsonProperty("_Gradient")]
    [LogicOverridable("Gradient")]
    [LayerProperty(FallbackMember = nameof(CreateDefaultGradient), CacheFallback = true)]
    public partial EffectBrush Gradient { get; set; }

    private static EffectBrush CreateDefaultGradient() => new(EffectBrush.BrushType.Linear);

    public override void Default()
    {
        base.Default();
        Gradient = new EffectBrush(EffectBrush.BrushType.Linear);
    }
}

[LogicOverrideIgnoreProperty(nameof(LayerHandlerProperties.StoredPrimaryColor))]
[LogicOverrideIgnoreProperty("SecondaryColor")]
[LayerHandlerMeta(Name = "Percent (Gradient)", IsDefault = true)]
public sealed class PercentGradientLayerHandler : LayerHandler<PercentGradientLayerHandlerProperties>, ILayerEditorSource
{
    private ZoneKeyPercentDrawer _percentDrawer;

    public PercentGradientLayerHandler() : base("PercentLayer")
    {
        _percentDrawer = new ZoneKeyPercentDrawer(EffectLayer);
    }

    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            LayerEditorField.For("Current Value", (PercentGradientLayerHandlerProperties properties) => properties.VariablePath)
                with { OverridePropertyName = nameof(PercentLayerHandlerProperties.Value) },
            LayerEditorField.For("Maximum Value", (PercentGradientLayerHandlerProperties properties) => properties.MaxVariablePath)
                with { OverridePropertyName = nameof(PercentLayerHandlerProperties.MaxValue) },
            LayerEditorField.For("Percent Gradient", (PercentGradientLayerHandlerProperties properties) => properties.Gradient),
            LayerEditorField.For("Effect Type", (PercentGradientLayerHandlerProperties properties) => properties.PercentType),
            LayerEditorField.For("Blink threshold (%)", (PercentGradientLayerHandlerProperties properties) => properties.BlinkThreshold)
                with { Number = new(0, 100, 1) { Scale = 100, WholeNumbers = true } },
            LayerEditorField.For("Reverse blink threshold", (PercentGradientLayerHandlerProperties properties) => properties.BlinkDirection)),
        new LayerEditorColumn(
            LayerEditorField.For("Affected Keys", (PercentGradientLayerHandlerProperties properties) => properties.StoredSequence)
                with { RecordingTag = "PercentLayer" }));

    public LayerEditorDefinition GetEditorDefinition() => Definition;

    public override EffectLayer Render(IGameState gameState)
    {
        EffectLayer.Clear();

        if (Invalidated)
        {
            _percentDrawer = new ZoneKeyPercentDrawer(EffectLayer);
            Invalidated = false;
        }

        var value = Properties.Logic?.Value ?? gameState.GetNumber(Properties.VariablePath);
        var maxvalue = Properties.Logic?.MaxValue ?? gameState.GetNumber(Properties.MaxVariablePath);

        _percentDrawer.PercentEffect(Properties.Gradient.GetColorSpectrum(), Properties.Sequence, value, maxvalue, Properties.PercentType,
            Properties.BlinkThreshold, Properties.BlinkDirection);
        return EffectLayer;
    }

    public override void SetApplication(Application profile)
    {
        if (!double.TryParse(Properties.VariablePath.GsiPath, CultureInfo.InvariantCulture, out _) &&
            !string.IsNullOrWhiteSpace(Properties.VariablePath.GsiPath) &&
            !profile.ParameterLookup.IsValidParameter(Properties.VariablePath.GsiPath)
           )
            Properties.VariablePath = VariablePath.Empty;

        if (!double.TryParse(Properties.MaxVariablePath.GsiPath, CultureInfo.InvariantCulture, out _) &&
            !string.IsNullOrWhiteSpace(Properties.MaxVariablePath.GsiPath) &&
            !profile.ParameterLookup.IsValidParameter(Properties.MaxVariablePath.GsiPath)
           )
            Properties.MaxVariablePath = VariablePath.Empty;
        base.SetApplication(profile);
    }

    public override void Dispose()
    {
        EffectLayer.Dispose();
        _percentDrawer.Dispose();
        base.Dispose();
    }
}
