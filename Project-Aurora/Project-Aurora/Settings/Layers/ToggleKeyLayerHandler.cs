using System;
using System.ComponentModel;
using System.Threading.Tasks;
using AuroraRgb.BrushAdapters;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Modules;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers.Editor;
using Common;
using Newtonsoft.Json;

namespace AuroraRgb.Settings.Layers;

public sealed partial class ToggleKeyLayerHandlerProperties : LayerHandlerProperties2Color {

    private Keybind[]? _triggerKeys;
    [JsonProperty("_TriggerKeys")]
    public Keybind[] TriggerKeys
    {
        get => Logic?._triggerKeys ?? _triggerKeys ?? [];
        set => _triggerKeys = value;
    }

    public override void Default() {
        base.Default();
        _triggerKeys = [];
    }
}

public sealed class ToggleKeyLayerHandler() : LayerHandler<ToggleKeyLayerHandlerProperties>("ToggleKeyLayer"), ILayerEditorSource
{
    private bool _state = true;

    protected override async Task Initialize()
    {
        await base.Initialize();
        
        (await InputsModule.InputEvents).KeyDown += InputEvents_KeyDown;
    }

    public override void Dispose()
    {
        InputsModule.InputEvents.Result.KeyDown -= InputEvents_KeyDown;
        base.Dispose();
    }

    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            LayerEditorField.For("Default Color", (ToggleKeyLayerHandlerProperties properties) => properties._PrimaryColor),
            LayerEditorField.For("Toggle Color", (ToggleKeyLayerHandlerProperties properties) => properties.SecondaryColor)),
        new LayerEditorColumn(
            LayerEditorField.For("Trigger Keys", (ToggleKeyLayerHandlerProperties properties) => properties.TriggerKeys),
            LayerEditorField.For("Affected Keys", (ToggleKeyLayerHandlerProperties properties) => properties._Sequence)
                with { RecordingTag = "ToggleKeyLayer" }));

    public LayerEditorDefinition GetEditorDefinition() => Definition;

    public override EffectLayer Render(IGameState gameState)
    {
        if (Invalidated)
        {
            EffectLayer.Clear();
            Invalidated = false;
        }
        EffectLayer.Set(Properties.Sequence, _state ? Properties.PrimaryColor : Properties.SecondaryColor);
        return EffectLayer;
    }

    private void InputEvents_KeyDown(object? sender, EventArgs e)
    {
        foreach (var kb in Properties.TriggerKeys)
            if (kb.IsPressed())
                _state = !_state;
    }
}
