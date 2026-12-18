using System;
using System.Drawing;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles.Payday_2.GSI;
using AuroraRgb.Profiles.Payday_2.GSI.Nodes;
using AuroraRgb.Settings;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Utils;
using Common.Devices;
using Newtonsoft.Json;

namespace AuroraRgb.Profiles.Payday_2.Layers;

public partial class PD2BackgroundLayerHandlerProperties : LayerHandlerProperties2Color
{
    private Color? _ambientColor;

    [JsonProperty("_AmbientColor")]
    public Color AmbientColor
    {
        get => Logic?._AmbientColor ?? _ambientColor ?? Color.Empty;
        set => _ambientColor = value;
    }

    private Color? _assaultColor;

    [JsonProperty("_AssaultColor")]
    public Color AssaultColor
    {
        get => Logic?._AssaultColor ?? _assaultColor ?? Color.Empty;
        set => _assaultColor = value;
    }

    private Color? _wintersColor;

    [JsonProperty("_WintersColor")]
    public Color WintersColor
    {
        get => Logic?._WintersColor ?? _wintersColor ?? Color.Empty;
        set => _wintersColor = value;
    }

    private float? _assaultSpeedMultiplier;

    [JsonProperty("_AssaultSpeedMultiplier")]
    public float AssaultSpeedMultiplier
    {
        get => Logic?._AssaultSpeedMultiplier ?? _assaultSpeedMultiplier ?? 0.0F;
        set => _assaultSpeedMultiplier = value;
    }

    private Color? _assaultFadeColor;

    [JsonProperty("_AssaultFadeColor")]
    public Color AssaultFadeColor
    {
        get => Logic?._AssaultFadeColor ?? _assaultFadeColor ?? Color.Empty;
        set => _assaultFadeColor = value;
    }

    private bool? _assaultAnimationEnabled;

    [JsonProperty("_AssaultAnimationEnabled")]
    public bool AssaultAnimationEnabled
    {
        get => Logic?._AssaultAnimationEnabled ?? _assaultAnimationEnabled ?? false;
        set => _assaultAnimationEnabled = value;
    }

    private Color? _lowSuspicionColor;

    [JsonProperty("_LowSuspicionColor")]
    public Color LowSuspicionColor
    {
        get => Logic?._LowSuspicionColor ?? _lowSuspicionColor ?? Color.Empty;
        set => _lowSuspicionColor = value;
    }

    private Color? _mediumSuspicionColor;

    [JsonProperty("_MediumSuspicionColor")]
    public Color MediumSuspicionColor
    {
        get => Logic?._MediumSuspicionColor ?? _mediumSuspicionColor ?? Color.Empty;
        set => _mediumSuspicionColor = value;
    }

    private Color? _highSuspicionColor;

    [JsonProperty("_HighSuspicionColor")]
    public Color HighSuspicionColor
    {
        get => Logic?._HighSuspicionColor ?? _highSuspicionColor ?? Color.Empty;
        set => _highSuspicionColor = value;
    }

    private bool? _showSuspicion;

    [JsonProperty("_ShowSuspicion")]
    public bool ShowSuspicion
    {
        get => Logic?._ShowSuspicion ?? _showSuspicion ?? false;
        set => _showSuspicion = value;
    }

    private PercentEffectType? _suspicionEffectType;

    [JsonProperty("_SuspicionEffectType")]
    public PercentEffectType SuspicionEffectType
    {
        get => Logic?._SuspicionEffectType ?? _suspicionEffectType ?? PercentEffectType.AllAtOnce;
        set => _suspicionEffectType = value;
    }

    private bool? _peripheralUse;

    [JsonProperty("_PeripheralUse")]
    public bool PeripheralUse
    {
        get => Logic?._PeripheralUse ?? _peripheralUse ?? false;
        set => _peripheralUse = value;
    }

    public override void Default()
    {
        base.Default();

        _ambientColor = Color.FromArgb(158, 205, 255);
        _assaultColor = Color.FromArgb(158, 205, 255);
        _wintersColor = Color.FromArgb(221, 99, 33);
        _assaultSpeedMultiplier = 1.0f;
        _assaultFadeColor = Color.FromArgb(255, 255, 255);
        _assaultAnimationEnabled = true;
        _lowSuspicionColor = Color.FromArgb(0, 0, 0, 255);
        _mediumSuspicionColor = Color.FromArgb(255, 0, 0, 255);
        _highSuspicionColor = Color.FromArgb(255, 255, 0, 0);
        _showSuspicion = true;
        _suspicionEffectType = PercentEffectType.Progressive;
        _peripheralUse = true;
    }
}

public class PD2BackgroundLayerHandler : LayerHandler<PD2BackgroundLayerHandlerProperties, BitmapEffectLayer>, ILayerEditorSource
{
    private float _noReturnFlashamount = 1.0f;
    private float _noReturnTimeleft;

    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            new LayerEditorPanel("Background",
                LayerEditorField.For("Ambient Color", (PD2BackgroundLayerHandlerProperties properties) => properties.AmbientColor),
                LayerEditorField.For("Use background color with other peripheral devices", (PD2BackgroundLayerHandlerProperties properties) => properties.PeripheralUse)),
            new LayerEditorPanel("Assault",
                LayerEditorField.For("Assault Color", (PD2BackgroundLayerHandlerProperties properties) => properties.AssaultColor),
                LayerEditorField.For("Captain Winters Color", (PD2BackgroundLayerHandlerProperties properties) => properties.WintersColor),
                LayerEditorField.For("Assault Speed", (PD2BackgroundLayerHandlerProperties properties) => properties.AssaultSpeedMultiplier)
                    with { Number = new(0.5, 1.5, null) { Slider = true, Format = "x {0:0.00}" } },
                LayerEditorField.For("Assault Fade Color", (PD2BackgroundLayerHandlerProperties properties) => properties.AssaultFadeColor),
                LayerEditorField.For("Enable assault animation", (PD2BackgroundLayerHandlerProperties properties) => properties.AssaultAnimationEnabled))),
        new LayerEditorColumn(
            new LayerEditorPanel("Suspicion",
                LayerEditorField.For("Show the suspicion meter in the background", (PD2BackgroundLayerHandlerProperties properties) => properties.ShowSuspicion),
                LayerEditorField.For("Low Suspicion Color", (PD2BackgroundLayerHandlerProperties properties) => properties.LowSuspicionColor),
                LayerEditorField.For("Medium Suspicion Color", (PD2BackgroundLayerHandlerProperties properties) => properties.MediumSuspicionColor),
                LayerEditorField.For("High Suspicion Color", (PD2BackgroundLayerHandlerProperties properties) => properties.HighSuspicionColor),
                LayerEditorField.For("Suspicion Effect Type", (PD2BackgroundLayerHandlerProperties properties) => properties.SuspicionEffectType))));

    public LayerEditorDefinition GetEditorDefinition() => Definition;

    public override EffectLayer Render(IGameState state)
    {
        if (state is not GameState_PD2 pd2) return EmptyLayer.Instance;
        var bgColor = Properties.AmbientColor;

        var currenttime = Time.GetMillisecondsSinceEpoch();

        if (pd2.Level.Phase is LevelPhase.Assault or LevelPhase.Winters && pd2.Game.State == GameStates.Ingame)
        {
            if (pd2.Level.Phase == LevelPhase.Assault)
                bgColor = Properties.AssaultColor;
            else if (pd2.Level.Phase == LevelPhase.Winters)
                bgColor = Properties.WintersColor;

            var blendPercent = Math.Pow(Math.Sin(((currenttime % 1300L) / 1300.0D) * Properties.AssaultSpeedMultiplier * 2.0D * Math.PI), 2.0D);

            bgColor = ColorUtils.BlendColors(Properties.AssaultFadeColor, bgColor, blendPercent);

            if (Properties.AssaultAnimationEnabled)
            {

                var effectContours = Color.FromArgb(200, Color.Black);
                var animationStageYoffset = 20.0f;
                var animationRepeatKeyframes = 250.0f; //Effects.canvas_width * 2.0f;

                /* Effect visual:

                    / /  ----  / /

                    */

                /*
                     * !!!NOTE: TO BE REWORKED INTO ANIMATIONS!!!

                    EffectColorFunction line1_col_func = new EffectColorFunction(
                        new EffectLine(-1f, Effects.canvas_width + assault_yoffset + animation_stage_yoffset),
                        new ColorSpectrum(effect_contours),
                        2);

                    EffectColorFunction line2_col_func = new EffectColorFunction(
                        new EffectLine(-1f, Effects.canvas_width + assault_yoffset + 9.0f + animation_stage_yoffset),
                        new ColorSpectrum(effect_contours),
                        2);

                    EffectColorFunction line3_col_func = new EffectColorFunction(
                        new EffectLine(new EffectPoint(Effects.canvas_width + assault_yoffset + 17.0f + animation_stage_yoffset, Effects.canvas_height / 2.0f), new EffectPoint(Effects.canvas_width + assault_yoffset + 34.0f + animation_stage_yoffset, Effects.canvas_height / 2.0f), true),
                        new ColorSpectrum(effect_contours),
                        6);

                    EffectColorFunction line4_col_func = new EffectColorFunction(
                        new EffectLine(-1f, Effects.canvas_width + assault_yoffset + 52.0f + animation_stage_yoffset),
                        new ColorSpectrum(effect_contours),
                        2);

                    EffectColorFunction line5_col_func = new EffectColorFunction(
                        new EffectLine(-1f, Effects.canvas_width + assault_yoffset + 61.0f + animation_stage_yoffset),
                        new ColorSpectrum(effect_contours),
                        2);

                    assault_yoffset -= 0.50f;
                    assault_yoffset = assault_yoffset % animation_repeat_keyframes;

                    bg_layer.AddPostFunction(line1_col_func);
                    bg_layer.AddPostFunction(line2_col_func);
                    //bg_layer.AddPostFunction(line3_col_func);
                    bg_layer.AddPostFunction(line4_col_func);
                    bg_layer.AddPostFunction(line5_col_func);

                    */
            }

            EffectLayer.FillOver(in bgColor);

            if (Properties.PeripheralUse)
                EffectLayer.Set(DeviceKeys.Peripheral, in bgColor);
        }
        else if (pd2.Level.Phase == LevelPhase.Stealth && pd2.Game.State == GameStates.Ingame)
        {
            if (Properties.ShowSuspicion)
            {
                var percentSuspicious = pd2.Players.LocalPlayer.SuspicionAmount / 1.0;

                var suspicionSpec = new ColorSpectrum(Properties.LowSuspicionColor, Properties.HighSuspicionColor);
                suspicionSpec.SetColorAt(0.5f, Properties.MediumSuspicionColor);

                var suspicionSequence = new KeySequence(new FreeFormObject(0, 0, 1.0f / (Effects.Canvas.EditorToCanvasWidth / Effects.Canvas.Width), 1.0f / (Effects.Canvas.EditorToCanvasHeight / Effects.Canvas.Height)));

                EffectLayer.PercentEffect(suspicionSpec, suspicionSequence, percentSuspicious, 1.0D, Properties.SuspicionEffectType);

                if (Properties.PeripheralUse)
                    EffectLayer.Set(DeviceKeys.Peripheral, suspicionSpec.GetColorAt((float)percentSuspicious));
            }
        }
        else if (pd2.Level.Phase == LevelPhase.Point_of_no_return && pd2.Game.State == GameStates.Ingame)
        {
            var noReturnSpec = new ColorSpectrum(Color.Red, Color.Yellow);
            if (pd2.Level.NoReturnTime != _noReturnTimeleft)
            {
                _noReturnTimeleft = pd2.Level.NoReturnTime;
                _noReturnFlashamount = 1.0f;
            }

            var noReturnColor = noReturnSpec.GetColorAt(_noReturnFlashamount);
            _noReturnFlashamount -= 0.05f;

            if (_noReturnFlashamount < 0.0f)
                _noReturnFlashamount = 0.0f;

            EffectLayer.FillOver(in noReturnColor);

            if (Properties.PeripheralUse)
                EffectLayer.Set(DeviceKeys.Peripheral, in noReturnColor);
        }
        else
        {
            EffectLayer.FillOver(in bgColor);

            if (Properties.PeripheralUse)
                EffectLayer.Set(DeviceKeys.Peripheral, in bgColor);
        }

        return EffectLayer;
    }
}
