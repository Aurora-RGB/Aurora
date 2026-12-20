using System;
using System.ComponentModel;
using System.Drawing;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles.Payday_2.GSI;
using AuroraRgb.Profiles.Payday_2.GSI.Nodes;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Utils;
using Common.Devices;
using Newtonsoft.Json;

namespace AuroraRgb.Profiles.Payday_2.Layers;

public partial class PD2StatesLayerHandlerProperties : LayerHandlerProperties2Color
{

    [JsonProperty("_DownedColor")]
    [LayerProperty]
    public partial Color DownedColor { get; set; }

    [JsonProperty("_ArrestedColor")]
    [LayerProperty]
    public partial Color ArrestedColor { get; set; }

    [JsonProperty("_SwanSongColor")]
    [LayerProperty]
    public partial Color SwanSongColor { get; set; }

    [JsonProperty("_ShowSwanSong")]
    [LayerProperty]
    public partial bool ShowSwanSong { get; set; }

    [JsonProperty("_SwanSongSpeedMultiplier")]
    [LayerProperty]
    public partial float SwanSongSpeedMultiplier { get; set; }

    public override void Default()
    {
        base.Default();

        _downedColor = Color.White;
        _arrestedColor = Color.DarkRed;
        _showSwanSong = true;
        _swanSongColor = Color.FromArgb(158, 205, 255);
        _swanSongSpeedMultiplier = 1.0f;
    }

}

public class PD2StatesLayerHandler() : LayerHandler<PD2StatesLayerHandlerProperties>("PD2StatesLayerHandler"), ILayerEditorSource
{
    private readonly EffectLayer _swansongLayer = new BitmapEffectLayer("Payday 2 - Swansong", true);

    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            LayerEditorField.For("Downed Color", (PD2StatesLayerHandlerProperties properties) => properties.DownedColor),
            LayerEditorField.For("Arrested Color", (PD2StatesLayerHandlerProperties properties) => properties.ArrestedColor)),
        new LayerEditorColumn(
            new LayerEditorPanel("Swan Song",
                LayerEditorField.For("Enable Swan Song effect", (PD2StatesLayerHandlerProperties properties) => properties.ShowSwanSong),
                LayerEditorField.For("Swan Song Color", (PD2StatesLayerHandlerProperties properties) => properties.SwanSongColor),
                LayerEditorField.For("Swan Song Speed", (PD2StatesLayerHandlerProperties properties) => properties.SwanSongSpeedMultiplier)
                    with { Number = new(0.5, 1.5, null) { Slider = true, Format = "x {0:0.00}" } })));

    public LayerEditorDefinition GetEditorDefinition() => Definition;

    public override EffectLayer Render(IGameState gameState)
    {
        if (gameState is not GameState_PD2 pd2State) return EmptyLayer.Instance;

        if (pd2State.Game.State != GameStates.Ingame) return EmptyLayer.Instance;
        switch (pd2State.LocalPlayer.State)
        {
            case PlayerState.Incapacitated or PlayerState.Bleed_out or PlayerState.Fatal:
            {
                var incapAlpha = (int)(pd2State.LocalPlayer.DownTime > 10 ? 0 : 255 * (1.0D - pd2State.LocalPlayer.DownTime / 10.0D));

                if (incapAlpha > 255)
                    incapAlpha = 255;
                else if (incapAlpha < 0)
                    incapAlpha = 0;

                var incapColor = Color.FromArgb(incapAlpha, Properties.DownedColor);

                EffectLayer.FillOver(in incapColor);
                EffectLayer.Set(DeviceKeys.Peripheral, in incapColor);
                break;
            }
            case PlayerState.Arrested:
                EffectLayer.FillOver(Properties.ArrestedColor);
                EffectLayer.Set(DeviceKeys.Peripheral, Properties.ArrestedColor);
                break;
        }

        if (!pd2State.LocalPlayer.SwanSong || !Properties.ShowSwanSong) return EffectLayer;
        var blendPercent = Math.Pow(Math.Cos(Time.GetMillisecondsSinceEpoch() % 1300L / 1300.0D * Properties.SwanSongSpeedMultiplier * 2.0D * Math.PI), 2.0D);

        var swansongColor = ColorUtils.MultiplyColorByScalar(Properties.SwanSongColor, blendPercent);

        _swansongLayer.Set(DeviceKeys.Peripheral, swansongColor);

        EffectLayer.Add(_swansongLayer);
        return EffectLayer;
    }

    protected override void PropertiesChanged(object? sender, PropertyChangedEventArgs args)
    {
        base.PropertiesChanged(sender, args);
        
        _swansongLayer.Set(DeviceKeys.Peripheral, Properties.SwanSongColor);
    }
}
