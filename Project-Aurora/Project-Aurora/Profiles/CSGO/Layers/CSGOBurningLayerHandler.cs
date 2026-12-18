using System;
using System.Drawing;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles.CSGO.GSI;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Utils;
using Newtonsoft.Json;

namespace AuroraRgb.Profiles.CSGO.Layers;

public partial class CSGOBurningLayerHandlerProperties : LayerHandlerProperties2Color
{
    private Color? _burningColor;

    [JsonProperty("_BurningColor")]
    public Color BurningColor
    {
        get => Logic?._BurningColor ?? _burningColor ?? Color.Empty;
        set => _burningColor = value;
    }

    private bool? _animated;

    [JsonProperty("_Animated")]
    public bool Animated
    {
        get => Logic?._Animated ?? _animated ?? false;
        set => _animated = value;
    }

    public override void Default()
    {
        base.Default();

        _burningColor = Color.FromArgb(255, 70, 0);
        _animated = true;
    }
}

public class CSGOBurningLayerHandler() : LayerHandler<CSGOBurningLayerHandlerProperties>("CSGO - Burning"), ILayerEditorSource
{
    private readonly Random _randomizer = new();
    private Color _currentColor = Color.Transparent;

    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            LayerEditorField.For("Burning Color", (CSGOBurningLayerHandlerProperties properties) => properties.BurningColor),
            LayerEditorField.For("Animate the burning effect", (CSGOBurningLayerHandlerProperties properties) => properties.Animated)));

    public LayerEditorDefinition GetEditorDefinition() => Definition;

    public override EffectLayer Render(IGameState gameState)
    {
        if (gameState is not GameStateCsgo csgostate) return EmptyLayer.Instance;

        //Update Burning

        if (csgostate.Player.State.Burning <= 0) return EmptyLayer.Instance;
        var burnColor = Properties.BurningColor;

        if (Properties.Animated)
        {
            var redAdjusted = (int)(burnColor.R + Math.Cos((Time.GetMillisecondsSinceEpoch() + _randomizer.Next(75)) / 75.0) * 0.15 * 255);

            byte red = redAdjusted switch
            {
                > 255 => 255,
                < 0 => 0,
                _ => (byte) redAdjusted
            };

            var greenAdjusted = (int)(burnColor.G + Math.Sin((Time.GetMillisecondsSinceEpoch() + _randomizer.Next(150)) / 75.0) * 0.15 * 255);

            byte green = greenAdjusted switch
            {
                > 255 => 255,
                < 0 => 0,
                _ => (byte) greenAdjusted
            };

            var blueAdjusted = (int)(burnColor.B + Math.Cos((Time.GetMillisecondsSinceEpoch() + _randomizer.Next(225)) / 75.0) * 0.15 * 255);

            byte blue = blueAdjusted switch
            {
                > 255 => 255,
                < 0 => 0,
                _ => (byte) blueAdjusted
            };

            burnColor = Color.FromArgb(csgostate.Player.State.Burning, red, green, blue);
        }

        if (_currentColor == burnColor) return EffectLayer;
        _currentColor = burnColor;
        EffectLayer.Fill(in _currentColor);
        return EffectLayer;
    }
}
