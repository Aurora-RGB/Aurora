using System.Diagnostics;
using System.Drawing;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Settings.Overrides;
using AuroraRgb.Utils;
using Newtonsoft.Json;

namespace AuroraRgb.Settings.Layers;

public partial class RadialLayerProperties : LayerHandlerProperties {

    private static readonly SegmentedRadialBrushFactory DefaultFactory = new(new ColorStopCollection(
        [Color.Red, Color.Orange, Color.Yellow, Color.Lime, Color.Cyan, Color.Blue, Color.Purple, Color.Red]));

    private SegmentedRadialBrushFactory? _brush;
    [JsonProperty("_Brush")]
    public SegmentedRadialBrushFactory Brush
    {
        get => Logic?._brush ?? _brush ?? DefaultFactory;
        set => _brush = value;
    }

    // Number of degrees per second the brush rotates at.
    private int? _animationSpeed;
    [LogicOverridable("Animation Speed")] 
    [JsonProperty("_AnimationSpeed")]
    public int AnimationSpeed
    {
        get => Logic?._animationSpeed ?? _animationSpeed ?? 60;
        set => _animationSpeed = value;
    }

    public override void Default() {
        base.Default();
        _Sequence = new KeySequence(Effects.Canvas.WholeFreeForm);
        _brush = (SegmentedRadialBrushFactory)DefaultFactory.Clone();
        _animationSpeed = 60;
    }
}

public class RadialLayerHandler() : LayerHandler<RadialLayerProperties, BitmapEffectLayer>("RadialLayer"), ILayerEditorSource
{
    private readonly Stopwatch _sw = new();
    private float _angle;

    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            LayerEditorField.For("Gradient", (RadialLayerProperties properties) => properties.Brush.Colors),
            LayerEditorField.For("Rotation speed", (RadialLayerProperties properties) => properties.AnimationSpeed),
            LayerEditorField.For("Segment count", (RadialLayerProperties properties) => properties.Brush.SegmentCount)
                with { Number = new(1, 90, 1) }),
        new LayerEditorColumn(
            LayerEditorField.For("Affected Keys", (RadialLayerProperties properties) => properties._Sequence)
                with { RecordingTag = "RadialLayer" }));

    public LayerEditorDefinition GetEditorDefinition() => Definition;

    public override EffectLayer Render(IGameState gameState) {
        if (Invalidated)
        {
            EffectLayer.Clear();
            Invalidated = false;
        }
            
        // Calculate delta time
        var dt = _sw.Elapsed.TotalSeconds;
        _sw.Restart();

        // Update angle
        _angle = (_angle + (float)(dt * Properties.AnimationSpeed)) % 360;

        var area = Properties.Sequence.GetAffectedRegion();
        var brush = Properties.Brush.GetBrush(area, _angle);
        EffectLayer.Set(Properties.Sequence, brush);
        return EffectLayer;
    }
}
