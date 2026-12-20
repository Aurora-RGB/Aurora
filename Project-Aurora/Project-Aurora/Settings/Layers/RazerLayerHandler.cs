using System;
using System.Collections.Generic;
using System.Drawing;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Modules.Razer;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Settings.Overrides;
using Common.Devices;
using Common.Utils;
using Newtonsoft.Json;
using RazerSdkReader.Structures;

namespace AuroraRgb.Settings.Layers;

public partial class RazerLayerHandlerProperties : LayerHandlerProperties
{

    [JsonIgnore]
    private bool? _transparencyEnabled;
    [JsonProperty("_TransparencyEnabled")]
    [LogicOverridable("Enable Transparency")]
    [LayerProperty]
    public partial bool TransparencyEnabled { get; set; }

    [JsonProperty("_ColorPostProcessEnabled")]
    [LayerProperty]
    public partial bool ColorPostProcessEnabled { get; set; }

    [JsonProperty("_BrightnessChange")]
    [LayerProperty]
    public partial double BrightnessChange { get; set; }

    [JsonProperty("_SaturationChange")]
    [LayerProperty]
    public partial double SaturationChange { get; set; }

    [JsonProperty("_HueShift")]
    [LayerProperty]
    public partial double HueShift { get; set; }

    private Dictionary<DeviceKeys, DeviceKeys> _keyCloneMap = new();
    [JsonProperty("_KeyCloneMap")]
    [LayerProperty]
    public partial Dictionary<DeviceKeys, DeviceKeys> KeyCloneMap { get; set; }

    public override void Default()
    {
        base.Default();

        _transparencyEnabled = false;
        _colorPostProcessEnabled = false;
        _brightnessChange = 0;
        _saturationChange = 0;
        _hueShift = 0;
        _keyCloneMap = new Dictionary<DeviceKeys, DeviceKeys>();
    }
}

[LogicOverrideIgnoreProperty(nameof(LayerHandlerProperties.StoredPrimaryColor))]
[LogicOverrideIgnoreProperty(nameof(LayerHandlerProperties.StoredSequence))]
[LayerHandlerMeta(Name = "Razer Chroma", IsDefault = true)]
public class RazerLayerHandler() : LayerHandler<RazerLayerHandlerProperties>("Chroma Layer"), ILayerEditorSource
{
    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            new LayerEditorPanel("Color Adjustment",
                LayerEditorField.For("Enable Color Post Process", (RazerLayerHandlerProperties properties) => properties.ColorPostProcessEnabled),
                LayerEditorField.For("Brightness Change", (RazerLayerHandlerProperties properties) => properties.BrightnessChange)
                    with { Number = new(-1, 1, 0.001) { Slider = true }, EnabledWhen = new(nameof(RazerLayerHandlerProperties.ColorPostProcessEnabled), true) },
                LayerEditorField.For("Saturation Change", (RazerLayerHandlerProperties properties) => properties.SaturationChange)
                    with { Number = new(-1, 1, 0.001) { Slider = true }, EnabledWhen = new(nameof(RazerLayerHandlerProperties.ColorPostProcessEnabled), true) },
                LayerEditorField.For("Hue Shift", (RazerLayerHandlerProperties properties) => properties.HueShift)
                    with { Number = new(-180, 180, 1) { Slider = true }, EnabledWhen = new(nameof(RazerLayerHandlerProperties.ColorPostProcessEnabled), true) }),
            new LayerEditorPanel("Key Color Cloning",
                LayerEditorField.For("Key Clones", (RazerLayerHandlerProperties properties) => properties.KeyCloneMap))));

    public LayerEditorDefinition GetEditorDefinition() => Definition;

    private static readonly DeviceKeys[] DeviceKeysArray = DeviceKeysFactory.GetValuesInUnsignedOrder();

    public override EffectLayer Render(IGameState gameState)
    {
        if (!RzHelper.IsCurrentAppValid())
        {
            return EmptyLayer.Instance;
        }
        if (RzHelper.IsStale(this))
            return EffectLayer;

        foreach (var key in DeviceKeysArray)
        {
            if (!TryGetColor(key, out var color))
                continue;
                
            EffectLayer.Set(key, in color);
        }

        foreach (var target in Properties.KeyCloneMap)
            if(TryGetColor(target.Value, out var clr))
                EffectLayer.Set(target.Key, in clr);

        return EffectLayer;
    }

    private bool TryGetColor(DeviceKeys key, out Color color)
    {
        ChromaColor rColor;
        if (RazerLayoutMap.GenericKeyboard.TryGetValue(key, out var position))
            rColor = RzHelper.KeyboardColors[position[1] + position[0] * 22];
        else if (RazerLayoutMap.Mousepad.TryGetValue(key, out position))
            rColor = RzHelper.MousepadColors[position[0]];
        else if (RazerLayoutMap.Mouse.TryGetValue(key, out position))
            rColor = RzHelper.MouseColors[position[1] + position[0] * 7];
        else if (RazerLayoutMap.Headset.TryGetValue(key, out position))
            rColor = RzHelper.HeadsetColors[position[1]];
        else if (RazerLayoutMap.ChromaLink.TryGetValue(key, out position))
            rColor = RzHelper.ChromaLinkColors[position[0]];
        else
        {
            color = Color.Transparent;
            return false;
        }

        color = Properties.ColorPostProcessEnabled ? PostProcessColor(rColor) : FastTransform(rColor);

        return true;
    }

    private Color PostProcessColor(ChromaColor rzColor)
    {
        if (rzColor is { R: 0, G: 0, B: 0 })
            return Color.Black;

        var color = FastTransform(rzColor);
        
        if (Properties.BrightnessChange >= 0.001)
            color = CommonColorUtils.ChangeBrightness(color, Properties.BrightnessChange);
        if (Properties.SaturationChange >= 0.001)
            color = CommonColorUtils.ChangeSaturation(color, Properties.SaturationChange);
        if (Properties.HueShift >= 0.001)
            color = CommonColorUtils.ChangeHue(color, Properties.HueShift);

        return color;
    }

    private Color FastTransform(ChromaColor color)
    {
        return Properties.TransparencyEnabled ?
            CommonColorUtils.FastColorTransparent(color.R, color.G, color.B) :
            CommonColorUtils.FastColor(color.R, color.G, color.B);
    }
}
