using System.Globalization;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Settings.Overrides;
using Common.Utils;
using Newtonsoft.Json;

namespace AuroraRgb.Settings.Layers;

public partial class PercentLayerHandlerProperties : LayerHandlerProperties2Color
{
    private PercentEffectType? _percentType;
    [JsonProperty("_PercentType")]
    public PercentEffectType PercentType
    {
        get => Logic?._percentType ?? _percentType ?? PercentEffectType.Progressive_Gradual;
        set => _percentType = value;
    }

    private double? _blinkThreshold;
    [JsonProperty("_BlinkThreshold")]
    public double BlinkThreshold
    {
        get => Logic?._blinkThreshold ?? _blinkThreshold ?? 0.0;
        set => _blinkThreshold = value;
    }

    private bool? _blinkDirection;
    [JsonProperty("_BlinkDirection")]
    public bool BlinkDirection
    {
        get => Logic?._blinkDirection ?? _blinkDirection ?? false;
        set => _blinkDirection = value;
    }

    private bool? _blinkBackground;
    [JsonProperty("_BlinkBackground")]
    public bool BlinkBackground
    {
        get => Logic?._blinkBackground ?? _blinkBackground ?? false;
        set => _blinkBackground = value;
    }

    private VariablePath? _variablePath;
    [JsonProperty("_VariablePath")]
    public VariablePath VariablePath
    {
        get => Logic?._variablePath ?? _variablePath ?? VariablePath.Empty;
        set => _variablePath = value;
    }

    private VariablePath? _maxVariablePath;
    [JsonProperty("_MaxVariablePath")]
    public VariablePath MaxVariablePath
    {
        get => Logic?._maxVariablePath ?? _maxVariablePath ?? VariablePath.Empty;
        set => _maxVariablePath = value;
    }

    // These two properties work slightly differently to the others. These are special properties that allow for
    // override the value using the overrides system. These are not displayed/directly editable by the user and 
    // will not actually store a value (so should be ignored by the JSON serializers). If these have a value (non
    // null), then they will be used as the value/max value for the percent effect, else the _VariablePath and
    // _MaxVariablePaths will be resolved.
    [JsonIgnore]
    [LogicOverridable("Value")]
    public double? _Value { get; set; }

    [JsonIgnore]
    [LogicOverridable("Max Value")]
    public double? _MaxValue { get; set; }

    public override void Default()
    {
        base.Default();
        _PrimaryColor = CommonColorUtils.GenerateRandomColor();
        SecondaryColor = CommonColorUtils.GenerateRandomColor();
        _percentType = PercentEffectType.Progressive_Gradual;
        _blinkThreshold = 0.0;
        _blinkDirection = false;
        _blinkBackground = false;
    }
}

public class PercentLayerHandler<TProperty> : LayerHandler<TProperty>
    where TProperty : PercentLayerHandlerProperties, new()
{
    private double _value;
    private ZoneKeyPercentDrawer _percentDrawer;

    public PercentLayerHandler() : base("PercentLayer")
    {
        _percentDrawer = new ZoneKeyPercentDrawer(EffectLayer);
    }

    public override EffectLayer Render(IGameState gameState)
    {
        var keySequence = Properties.Sequence;

        if (Invalidated)
        {
            Invalidated = false;
            _value = -1;
            _percentDrawer = new ZoneKeyPercentDrawer(EffectLayer);
        }
        var value = Properties.Logic?._Value ?? gameState.GetNumber(Properties.VariablePath);
        if (MathUtils.NearlyEqual(_value, value, 0.0001) && !Invalidated)
        {
            return EffectLayer;
        }
        _value = value;

        var maxvalue = Properties.Logic?._MaxValue ?? gameState.GetNumber(Properties.MaxVariablePath);

        EffectLayer.Clear();
        _percentDrawer.PercentEffect(Properties.PrimaryColor, Properties.SecondaryColor, keySequence, value, maxvalue,
            Properties.PercentType, Properties.BlinkThreshold, Properties.BlinkDirection, Properties.BlinkBackground);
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
        _percentDrawer.Dispose();
        base.Dispose();
    }
}

public class PercentLayerHandler : PercentLayerHandler<PercentLayerHandlerProperties>, ILayerEditorSource
{
    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            LayerEditorField.For("Current Value", (PercentLayerHandlerProperties properties) => properties.VariablePath),
            LayerEditorField.For("Maximum Value", (PercentLayerHandlerProperties properties) => properties.MaxVariablePath),
            LayerEditorField.For("Progress Color", (PercentLayerHandlerProperties properties) => properties._PrimaryColor),
            LayerEditorField.For("Background Color", (PercentLayerHandlerProperties properties) => properties.SecondaryColor),
            LayerEditorField.For("Effect Type", (PercentLayerHandlerProperties properties) => properties.PercentType),
            LayerEditorField.For("Blink threshold (%)", (PercentLayerHandlerProperties properties) => properties.BlinkThreshold)
                with { Number = new(0, 100, 1) { Scale = 100, WholeNumbers = true } },
            LayerEditorField.For("Reverse blink threshold", (PercentLayerHandlerProperties properties) => properties.BlinkDirection),
            LayerEditorField.For("Blink background instead", (PercentLayerHandlerProperties properties) => properties.BlinkBackground)),
        new LayerEditorColumn(
            LayerEditorField.For("Affected Keys", (PercentLayerHandlerProperties properties) => properties._Sequence)
                with { RecordingTag = "PercentLayer" }));

    public LayerEditorDefinition GetEditorDefinition() => Definition;
}
