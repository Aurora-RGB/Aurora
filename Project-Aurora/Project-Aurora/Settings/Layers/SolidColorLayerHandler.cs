using System.ComponentModel;
using System.Drawing;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers.Editor;

namespace AuroraRgb.Settings.Layers;

public class SolidColorLayerHandler() : LayerHandler<LayerHandlerProperties>("SolidColorLayer"), ILayerEditorSource
{
    private KeySequence _propertiesSequence = new();
    private Color _color = Color.Transparent;

    private static readonly LayerEditorDefinition Definition = new(new LayerEditorColumn(
        LayerEditorField.For("Color", (LayerHandlerProperties properties) => properties.StoredPrimaryColor),
        LayerEditorField.For("Affected Keys", (LayerHandlerProperties properties) => properties.StoredSequence)
            with { RecordingTag = "SolidColorLayer" }));

    public LayerEditorDefinition GetEditorDefinition() => Definition;

    public override EffectLayer Render(IGameState gameState)
    {
        EffectLayer.Clear();
        EffectLayer.Set(_propertiesSequence, in _color);
        return EffectLayer;
    }

    protected override void PropertiesChanged(object? sender, PropertyChangedEventArgs args)
    {
        base.PropertiesChanged(sender, args);
        _propertiesSequence = Properties.Sequence;
        _color = Properties.PrimaryColor;
    }
}
