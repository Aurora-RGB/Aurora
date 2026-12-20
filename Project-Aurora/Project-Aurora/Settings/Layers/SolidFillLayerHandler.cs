using AuroraRgb.BrushAdapters;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Settings.Overrides;
using Common;
using Common.Utils;

namespace AuroraRgb.Settings.Layers;

public partial class SolidFillLayerHandlerProperties : LayerHandlerProperties
{

    public override void Default()
    {
        base.Default();
        StoredPrimaryColor = CommonColorUtils.GenerateRandomColor();
    }
}

[LogicOverrideIgnoreProperty(nameof(LayerHandlerProperties.StoredSequence))]
public sealed class SolidFillLayerHandler() : LayerHandler<SolidFillLayerHandlerProperties>("SolidFillLayerHandler"), ILayerEditorSource
{
    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            LayerEditorField.For("Color", (SolidFillLayerHandlerProperties properties) => properties.StoredPrimaryColor)));

    public LayerEditorDefinition GetEditorDefinition() => Definition;

    public override EffectLayer Render(IGameState gameState)
    {
        EffectLayer.Fill(Properties.PrimaryColor);
        return EffectLayer;
    }
}
