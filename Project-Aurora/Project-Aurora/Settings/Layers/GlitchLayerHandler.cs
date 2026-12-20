using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Settings.Overrides;
using AuroraRgb.Utils;
using Common.Devices;
using Common.Utils;
using Newtonsoft.Json;

namespace AuroraRgb.Settings.Layers;

public partial class GlitchLayerHandlerProperties : LayerHandlerProperties2Color
{

    [JsonProperty("_UpdateInterval")]
    [LayerProperty(1.0)]
    public partial double UpdateInterval { get; set; }


    [JsonProperty("_AllowTransparency")]
    [LayerProperty]
    public partial bool AllowTransparency { get; set; }

    private void OnUpdateIntervalChanged() => OnPropertiesChanged(this);

    private void OnAllowTransparencyChanged() => OnPropertiesChanged(this);

    public override void Default()
    {
        base.Default();
        _updateInterval = 1.0;
        _allowTransparency = false;
        StoredSequence = new KeySequence(Effects.Canvas.WholeFreeForm);
    }
}

[LogicOverrideIgnoreProperty(nameof(LayerHandlerProperties.StoredPrimaryColor))]
[LogicOverrideIgnoreProperty("SecondaryColor")]
public class GlitchLayerHandler() : LayerHandler<GlitchLayerHandlerProperties>("Glitch Layer"), ILayerEditorSource
{
    private readonly Random _randomizer = new();
    private readonly Dictionary<DeviceKeys, Color> _glitchColors = new();
    private readonly ZoneKeysCache _zoneKeysCache = new();

    private long _previousTime;

    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            LayerEditorField.For("Update Interval (seconds)", (GlitchLayerHandlerProperties properties) => properties.UpdateInterval)
                with { Number = new(0.01, 120, 0.1) },
            LayerEditorField.For("Allow Transparency", (GlitchLayerHandlerProperties properties) => properties.AllowTransparency)),
        new LayerEditorColumn(
            LayerEditorField.For("Affected Keys", (GlitchLayerHandlerProperties properties) => properties.StoredSequence)
                with { RecordingTag = "PercentLayer" }));

    public LayerEditorDefinition GetEditorDefinition() => Definition;

    public override EffectLayer Render(IGameState gameState)
    {
        var currentTime = Time.GetMillisecondsSinceEpoch();
        if (_previousTime + Properties.UpdateInterval * 1000L > currentTime) return EffectLayer;
        _previousTime = currentTime;

        var keys = _zoneKeysCache.GetKeys();
        foreach (var key in keys)
        {
            Color clr;
            if (Properties.AllowTransparency)
                clr = _randomizer.Next() % 2 == 0 ? Color.Transparent : CommonColorUtils.GenerateRandomColor();
            else
                clr = CommonColorUtils.GenerateRandomColor();

            _glitchColors[key] = clr;
        }

        EffectLayer.Clear();
        foreach (var (key, color) in _glitchColors)
        {
            EffectLayer.Set(key, in color);
        }
        return EffectLayer;
    }

    protected override void PropertiesChanged(object? sender, PropertyChangedEventArgs args)
    {
        base.PropertiesChanged(sender, args);
        _glitchColors.Clear();
        _zoneKeysCache.SetSequence(Properties.Sequence);
    }

    public override void Dispose()
    {
        _zoneKeysCache.Dispose();
        base.Dispose();
    }
}
