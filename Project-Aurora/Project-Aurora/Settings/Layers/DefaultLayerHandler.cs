using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Settings.Overrides;

namespace AuroraRgb.Settings.Layers;

[LogicOverrideIgnoreProperty(nameof(LayerHandlerProperties.StoredPrimaryColor))]
[LogicOverrideIgnoreProperty(nameof(LayerHandlerProperties.StoredLayerOpacity))]
[LogicOverrideIgnoreProperty(nameof(LayerHandlerProperties.StoredEnabled))]
[LogicOverrideIgnoreProperty(nameof(LayerHandlerProperties.StoredSequence))]
[LayerHandlerMeta(Order = -1, IsDefault = true)]
public class DefaultLayerHandler : LayerHandler<LayerHandlerProperties, NoRenderLayer>, ILayerEditorSource
{
    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            new LayerEditorText("Select a layer type above.")));

    public LayerEditorDefinition GetEditorDefinition() => Definition;
}
