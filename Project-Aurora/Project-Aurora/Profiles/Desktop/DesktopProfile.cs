using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Settings;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Settings.Overrides.Logic;
using AuroraRgb.Settings.Overrides.Logic.String;
using Common.Devices;
using Common.Utils;
using Microsoft.Scripting.Utils;

namespace AuroraRgb.Profiles.Desktop;

public enum InteractiveEffects
{
    [Description("None")]
    None = 0,

    [Description("Key Wave")]
    Wave = 1,

    [Description("Key Wave (Filled)")]
    WaveFilled = 3,

    [Description("Key Fade")]
    KeyPress = 2,

    [Description("Arrow Flow")]
    ArrowFlow = 4,

    [Description("Key Wave (Rainbow)")]
    WaveRainbow = 5,
}

public class DesktopProfile : ApplicationProfile
{
    private Layer NightLightOverlay()
    {
        return new Layer("Night Light Filter", new SolidFillLayerHandler
            {
                Properties = new SolidFillLayerHandlerProperties
                {
                    StoredPrimaryColor = Color.FromArgb(127, 255, 255, 0),
                },
            }, new OverrideLogicBuilder()
                .SetDynamicBoolean(nameof(LayerHandlerProperties.StoredEnabled),
                    new BooleanGSIBoolean("Desktop/NightLightEnabled")
                )
                .SetLookupTable(nameof(LayerHandlerProperties.RenderMode),
                    new OverrideLookupTableBuilder<RenderMode>()
                        .AddEntry(RenderMode.Multiply, new BooleanConstant(true))
                )
                .SetDynamicColor(nameof(LayerHandlerProperties.StoredPrimaryColor),
                    new NumberConstant(1),
                    new NumberConstant(1),
                    new NumberGSINumeric("Desktop/NightLightColorG"),
                    new NumberGSINumeric("Desktop/NightLightColorB")
                )
        );
    }

    private Layer VolumeOverlay()
    {
        return new Layer("Volume Overlay", new PercentGradientLayerHandler
        {
            Properties = new PercentGradientLayerHandlerProperties
            {
                StoredSequence = new KeySequence([
                    DeviceKeys.VOLUME_MUTE, DeviceKeys.VOLUME_UP, DeviceKeys.VOLUME_DOWN
                ]),
                PercentType = PercentEffectType.AllAtOnce,
                Gradient = new EffectBrush(EffectBrush.BrushType.Linear)
                {
                    ColorGradients = new SortedDictionary<double, Color>
                    {
                        { 0f, Color.Red },
                        { 0.18f, Color.FromArgb(255, 251, 0) },
                        { 0.4f, Color.Lime },
                        { 0.8f, Color.FromArgb(138, 255, 200) },
                        { 1f, Color.FromArgb(91, 0, 255) }
                    },
                },
                VariablePath = new VariablePath("LocalPCInfo/SystemVolume"),
                MaxVariablePath = new VariablePath("1")
            },
        });
    }

    private Layer Pause()
    {
        return new Layer("Media Pause", new SolidColorLayerHandler
        {
            Properties = new LayerHandlerProperties
            {
                StoredPrimaryColor = Color.Yellow,
                StoredSequence = new KeySequence([
                    DeviceKeys.MEDIA_PLAY, DeviceKeys.MEDIA_PLAY_PAUSE
                ]),
            },
        }, new OverrideLogicBuilder()
            .SetDynamicBoolean(nameof(LayerHandlerProperties.StoredEnabled),
                new BooleanGSIBoolean("LocalPCInfo/Media/MediaPlaying")
            ));
    }

    private Layer Play()
    {
        return new Layer("Media Play", new SolidColorLayerHandler
        {
            Properties = new LayerHandlerProperties
            {
                StoredPrimaryColor = Color.Lime,
                StoredSequence = new KeySequence([
                    DeviceKeys.MEDIA_PLAY, DeviceKeys.MEDIA_PLAY_PAUSE
                ]),
            },
        }, new OverrideLogicBuilder()
            .SetDynamicBoolean(nameof(LayerHandlerProperties.StoredEnabled),
                new BooleanAnd(
                [
                    new BooleanGSIBoolean("LocalPCInfo/Media/HasMedia"), new BooleanNot(new BooleanGSIBoolean("LocalPCInfo/Media/MediaPlaying"))
                ])
            ));
    }

    private Layer Next()
    {
        return new Layer("Media Next", new SolidColorLayerHandler
        {
            Properties = new LayerHandlerProperties
            {
                StoredPrimaryColor = Color.Lime,
                StoredSequence = new KeySequence([
                    DeviceKeys.MEDIA_NEXT
                ]),
            },
        }, new OverrideLogicBuilder().SetDynamicBoolean(nameof(LayerHandlerProperties.StoredEnabled),
            new BooleanGSIBoolean("LocalPCInfo/Media/HasNextMedia")
        ));
    }

    private Layer Previous()
    {
        return new Layer("Media Previous", new SolidColorLayerHandler
        {
            Properties = new LayerHandlerProperties
            {
                StoredPrimaryColor = Color.Lime,
                StoredSequence = new KeySequence([
                    DeviceKeys.MEDIA_PREVIOUS
                ]),
            },
        }, new OverrideLogicBuilder().SetDynamicBoolean(nameof(LayerHandlerProperties.StoredEnabled),
            new BooleanGSIBoolean("LocalPCInfo/Media/HasPreviousMedia")
        ));
    }

    private Layer HasMedia()
    {
        return new Layer("Media Playing", new SolidColorLayerHandler
        {
            Properties = new LayerHandlerProperties
            {
                StoredPrimaryColor = Color.Red,
                StoredSequence = new KeySequence([
                    DeviceKeys.VOLUME_MUTE,
                    DeviceKeys.MEDIA_PREVIOUS,
                    DeviceKeys.MEDIA_PLAY, DeviceKeys.MEDIA_PLAY_PAUSE,
                    DeviceKeys.MEDIA_STOP,
                    DeviceKeys.MEDIA_NEXT
                ]),
            },
        }, new OverrideLogicBuilder().SetDynamicBoolean(nameof(LayerHandlerProperties.StoredEnabled),
            new BooleanGSIBoolean("LocalPCInfo/Media/HasMedia")
        ));
    }

    private void AddOverlays()
    {
        OverlayLayers.AddRange([
            NightLightOverlay(),
            VolumeOverlay(),
            Pause(),
            Play(),
            Next(),
            Previous(),
            HasMedia(),
        ]);
    }

    public override void Reset()
    {
        base.Reset();
        AddOverlays();

        var accentColorOverride = new OverrideLogicBuilder()
            .SetDynamicColor(nameof(LayerHandlerProperties.StoredPrimaryColor),
                new NumberMathsOperation(new NumberGSINumeric("LocalPCInfo/Desktop/AccentA"), MathsOperator.Div, new NumberConstant(255)),
                new NumberMathsOperation(new NumberGSINumeric("LocalPCInfo/Desktop/AccentR"), MathsOperator.Div, new NumberConstant(255)),
                new NumberMathsOperation(new NumberGSINumeric("LocalPCInfo/Desktop/AccentG"), MathsOperator.Div, new NumberConstant(255)),
                new NumberMathsOperation(new NumberGSINumeric("LocalPCInfo/Desktop/AccentB"), MathsOperator.Div, new NumberConstant(255))
            );

        Layers =
        [
            new("Num Lock", new LockColourLayerHandler
            {
                Properties = new LockColourLayerHandlerProperties
                {
                    StoredToggledKey = Keys.NumLock,
                    StoredPrimaryColor = CommonColorUtils.FastColor(108, 20, 255),
                    SecondaryColor = CommonColorUtils.FastColor(255, 0, 4, 120),
                    StoredSequence = new KeySequence([DeviceKeys.NUM_LOCK]),
                }
            }),

            new("Caps", new LockColourLayerHandler
            {
                Properties = new LockColourLayerHandlerProperties
                {
                    StoredToggledKey = Keys.Capital,
                    StoredPrimaryColor = CommonColorUtils.FastColor(164, 45, 69),
                    SecondaryColor = CommonColorUtils.FastColor(0, 0, 0, 0),
                    StoredSequence = new KeySequence([DeviceKeys.CAPS_LOCK]),
                }
            }),

            new("Ctrl Shortcuts", new ShortcutAssistantLayerHandler
            {
                Properties = new ShortcutAssistantLayerHandlerProperties
                {
                    StoredPrimaryColor = Color.Red,
                    ShortcutKeys =
                    [
                        new([Keys.LControlKey, Keys.X]),
                        new([Keys.LControlKey, Keys.C]),
                        new([Keys.LControlKey, Keys.V]),
                        new([Keys.LControlKey, Keys.Z]),
                        new([Keys.LControlKey, Keys.F4]),
                        new([Keys.LControlKey, Keys.A]),
                        new([Keys.LControlKey, Keys.D]),
                        new([Keys.LControlKey, Keys.R]),
                        new([Keys.LControlKey, Keys.Y]),
                        new([Keys.LControlKey, Keys.Right]),
                        new([Keys.LControlKey, Keys.Left]),
                        new([Keys.LControlKey, Keys.Down]),
                        new([Keys.LControlKey, Keys.Up]),
                        new([Keys.LControlKey, Keys.LMenu, Keys.Tab]),
                        new([Keys.LControlKey, Keys.LMenu, Keys.Delete]),
                        new([Keys.LControlKey, Keys.LShiftKey, Keys.Up]),
                        new([Keys.LControlKey, Keys.LShiftKey, Keys.Down]),
                        new([Keys.LControlKey, Keys.LShiftKey, Keys.Left]),
                        new([Keys.LControlKey, Keys.LShiftKey, Keys.Right]),
                        new([Keys.LControlKey, Keys.Escape]),
                        new([Keys.LControlKey, Keys.LShiftKey, Keys.Escape]),
                        new([Keys.LControlKey, Keys.Escape]),
                        new([Keys.LControlKey, Keys.F])
                    ],
                    PresentationType = ShortcutAssistantPresentationType.ProgressiveSuggestion,
                }
            }, accentColorOverride),

            new("Win Shortcuts", new ShortcutAssistantLayerHandler
            {
                Properties = new ShortcutAssistantLayerHandlerProperties
                {
                    StoredPrimaryColor = Color.Blue,
                    ShortcutKeys =
                    [
                        new([Keys.LWin, Keys.L]),
                        new([Keys.LWin, Keys.D]),
                        new([Keys.LWin, Keys.B]),
                        new([Keys.LWin, Keys.A]),
                        new([Keys.LWin, Keys.LMenu, Keys.D]),
                        new([Keys.LWin, Keys.E]),
                        new([Keys.LWin, Keys.G]),
                        new([Keys.LWin, Keys.I]),
                        new([Keys.LWin, Keys.M]),
                        new([Keys.LWin, Keys.P]),
                        new([Keys.LWin, Keys.R]),
                        new([Keys.LWin, Keys.S]),
                        new([Keys.LWin, Keys.Up]),
                        new([Keys.LWin, Keys.Down]),
                        new([Keys.LWin, Keys.Left]),
                        new([Keys.LWin, Keys.Right]),
                        new([Keys.LWin, Keys.Home]),
                        new([Keys.LWin, Keys.D])
                    ],
                    PresentationType = ShortcutAssistantPresentationType.ProgressiveSuggestion,
                }
            }, accentColorOverride),

            new("Alt Shortcuts", new ShortcutAssistantLayerHandler
            {
                Properties = new ShortcutAssistantLayerHandlerProperties
                {
                    StoredPrimaryColor = Color.Yellow,
                    ShortcutKeys =
                    [
                        new([Keys.LMenu, Keys.Tab]),
                        new([Keys.LMenu, Keys.F4]),
                        new([Keys.LMenu, Keys.Space]),
                        new([Keys.LMenu, Keys.Left]),
                        new([Keys.LMenu, Keys.Right]),
                        new([Keys.LMenu, Keys.PageUp]),
                        new([Keys.LMenu, Keys.PageDown]),
                        new([Keys.LMenu, Keys.Tab])
                    ],
                    PresentationType = ShortcutAssistantPresentationType.ProgressiveSuggestion,
                }
            }, accentColorOverride),

            new("Accent", new SolidColorLayerHandler
                {
                    Properties = new LayerHandlerProperties
                    {
                        StoredSequence = new KeySequence([
                            DeviceKeys.ESC, DeviceKeys.TILDE, DeviceKeys.TAB, DeviceKeys.CAPS_LOCK, DeviceKeys.LEFT_SHIFT,
                            DeviceKeys.LEFT_CONTROL,
                            DeviceKeys.LEFT_WINDOWS, DeviceKeys.LEFT_ALT, DeviceKeys.RIGHT_ALT, DeviceKeys.FN_Key, DeviceKeys.LEFT_FN,
                            DeviceKeys.APPLICATION_SELECT,
                            DeviceKeys.RIGHT_CONTROL, DeviceKeys.RIGHT_SHIFT, DeviceKeys.ENTER, DeviceKeys.BACKSPACE,
                            DeviceKeys.NUM_LOCK_LED, DeviceKeys.CAPS_LOCK_LED, DeviceKeys.SCROLL_LOCK_LED
                        ])
                    }
                },
                accentColorOverride.SetLookupTable(nameof(LayerHandlerProperties.StoredEnabled),
                    new OverrideLookupTableBuilder<bool>()
                        .AddEntry(false, new BooleanKeyDown(Keys.LControlKey))
                        .AddEntry(false, new BooleanKeyDown(Keys.LWin))
                        .AddEntry(false, new BooleanKeyDown(Keys.LMenu))
                        .AddEntry(false, new StringComparison(new String_ChromaSdkGame(), "", StringComparisonOperator.NotEqual))
                        .AddEntry(false, new StringComparison(new String_LightsyncGame(), "", StringComparisonOperator.NotEqual))
                        .AddEntry(false, new StringComparison(new String_IcueSdkGame(), "", StringComparisonOperator.NotEqual))
                )
            ),

            new("CPU Usage", new PercentLayerHandler
            {
                Properties = new PercentLayerHandlerProperties
                {
                    StoredPrimaryColor = Color.FromArgb(0, 205, 255),
                    SecondaryColor = Color.FromArgb(0, 65, 80),
                    PercentType = PercentEffectType.Progressive_Gradual,
                    StoredSequence = new KeySequence([
                        DeviceKeys.F1, DeviceKeys.F2, DeviceKeys.F3, DeviceKeys.F4,
                        DeviceKeys.F5, DeviceKeys.F6, DeviceKeys.F7, DeviceKeys.F8,
                        DeviceKeys.F9, DeviceKeys.F10, DeviceKeys.F11, DeviceKeys.F12
                    ]),
                    BlinkThreshold = 0.0,
                    BlinkDirection = false,
                    VariablePath = new VariablePath("LocalPCInfo/CPU/Usage"),
                    MaxVariablePath = new VariablePath("100")
                },
            })
            {
                Enabled = false,
            },

            new("RAM Usage", new PercentLayerHandler
            {
                Properties = new PercentLayerHandlerProperties
                {
                    StoredPrimaryColor = Color.FromArgb(255, 80, 0),
                    SecondaryColor = Color.FromArgb(90, 30, 0),
                    PercentType = PercentEffectType.Progressive_Gradual,
                    StoredSequence = new KeySequence([
                        DeviceKeys.ONE, DeviceKeys.TWO, DeviceKeys.THREE, DeviceKeys.FOUR,
                        DeviceKeys.FIVE, DeviceKeys.SIX, DeviceKeys.SEVEN, DeviceKeys.EIGHT,
                        DeviceKeys.NINE, DeviceKeys.ZERO, DeviceKeys.MINUS, DeviceKeys.EQUALS
                    ]),
                    BlinkThreshold = 0.0,
                    BlinkDirection = false,
                    VariablePath = new VariablePath("LocalPCInfo/RAM/Used"),
                    MaxVariablePath = new VariablePath("LocalPCInfo/RAM/Total")
                },
            })
            {
                Enabled = false,
            },

            new("Interactive Layer", new InteractiveLayerHandler
            {
                Properties = new InteractiveLayerHandlerProperties
                {
                    InteractiveEffect = InteractiveEffects.KeyPress,
                    StoredPrimaryColor = Color.FromArgb(127, 0, 255, 0),
                    SecondaryColor = Color.FromArgb(127, 255, 0, 0),
                    EffectSpeed = 32.5f,
                    EffectWidth = 4
                }
            }),

            new("Chroma Integration", new RazerLayerHandler()),
            new("Lightsync Integration", new LogitechLayerHandler()),
            new("iCUE Integration", new IcueSdkLayerHandler()),

            new("Gradient Wave", new GradientLayerHandler
            {
                Properties = new GradientLayerHandlerProperties
                {
                    Sequence =
                    {
                        Freeform = new FreeFormObject(0, 0, 1200, 260),
                        Type = KeySequenceType.FreeForm
                    },
                    GradientConfig = new LayerEffectConfig
                    {
                        Angle = 50,
                        Speed = 1.5f,
                        GradientSize = 19.5f,
                        AnimationType = AnimationType.TranslateXy,
                        Brush = new EffectBrush(EffectBrush.BrushType.Linear, EffectBrush.BrushWrap.Repeat)
                        {
                            Start = new PointF(0, -0.5f),
                            Center = new PointF(0, 0),
                            End = new PointF(1, 1),
                            ColorGradients = new SortedDictionary<double, Color>
                            {
                                { 0, CommonColorUtils.FastColor(0, 0, 0, 0) },
                                { 0.06593407690525055, CommonColorUtils.FastColor(0, 0, 0, 0) },
                                { 0.1538461595773697, CommonColorUtils.FastColor(153, 59, 237) },
                                { 0.24337075650691986, CommonColorUtils.FastColor(0, 0, 0, 0) },
                                { 0.4263019561767578, CommonColorUtils.FastColor(0, 0, 0, 0) },
                                { 0.5358933806419373, CommonColorUtils.FastColor(151, 183, 63) },
                                { 0.6483517289161682, CommonColorUtils.FastColor(0, 0, 0, 0) },
                                { 0.7614668011665344, CommonColorUtils.FastColor(0, 24, 24, 51) },
                                { 0.8626373410224915, CommonColorUtils.FastColor(129, 255, 239) },
                                { 0.9395604133605957, CommonColorUtils.FastColor(0, 24, 24, 51) },
                                { 1, CommonColorUtils.FastColor(0, 0, 0, 0) },
                            },
                        },
                    },
                    StoredLayerOpacity = 0.33f,
                }
            }),

            new("Gradient Wave 2", new GradientLayerHandler
            {
                Properties = new GradientLayerHandlerProperties
                {
                    Sequence =
                    {
                        Freeform = new FreeFormObject(0, 0, 1200, 260),
                        Type = KeySequenceType.FreeForm
                    },
                    GradientConfig = new LayerEffectConfig
                    {
                        Angle = 115,
                        Speed = 1,
                        AnimationReverse = true,
                        GradientSize = 12.25f,
                        AnimationType = AnimationType.TranslateXy,
                        Brush = new EffectBrush(EffectBrush.BrushType.Linear, EffectBrush.BrushWrap.Repeat)
                        {
                            Start = new PointF(0, -0.5f),
                            Center = new PointF(0, 0),
                            End = new PointF(1, 1),
                            ColorGradients = new SortedDictionary<double, Color>
                            {
                                { 0, CommonColorUtils.FastColor(0, 0, 0, 0) },
                                { 0.03296704590320587, CommonColorUtils.FastColor(0, 0, 0, 0) },
                                { 0.1538461595773697, CommonColorUtils.FastColor(153, 58, 249) },
                                { 0.2983158230781555, CommonColorUtils.FastColor(10, 0, 0, 0) },
                                { 0.39333492517471313, CommonColorUtils.FastColor(0, 0, 0, 0) },
                                { 0.5358933806419373, CommonColorUtils.FastColor(151, 87, 63) },
                                { 0.6868132948875427, CommonColorUtils.FastColor(4, 0, 0, 0) },
                                { 0.7230052351951599, CommonColorUtils.FastColor(0, 24, 24, 51) },
                                { 0.8626373410224915, CommonColorUtils.FastColor(129, 255, 135) },
                                { 0.9725274443626404, CommonColorUtils.FastColor(0, 24, 24, 51) },
                                { 1, CommonColorUtils.FastColor(0, 0, 0, 0) },
                            },
                        },
                    },
                    StoredLayerOpacity = 0.33f,
                }
            }),

            new("Brightness", new SolidFillLayerHandler
            {
                Properties = new SolidFillLayerHandlerProperties
                {
                    StoredPrimaryColor = Color.FromArgb(255, 255, 255, 255),
                    StoredLayerOpacity = 0.1f,
                }
            }),

            new("Background", new GradientLayerHandler
            {
                Properties = new GradientLayerHandlerProperties
                {
                    StoredLayerOpacity = 0.20f,
                    Sequence =
                    {
                        Freeform = new FreeFormObject(0, 0, 1200, 260),
                        Type = KeySequenceType.FreeForm
                    },
                    GradientConfig = new LayerEffectConfig
                    {
                        Angle = 0,
                        Speed = 1,
                        GradientSize = 0,
                        AnimationType = AnimationType.TranslateXy,
                        AnimationReverse = true,
                        Brush = new EffectBrush(new ColorSpectrum(
                            CommonColorUtils.FastColor(253, 83, 30),
                            CommonColorUtils.FastColor(136, 219, 61),
                            CommonColorUtils.FastColor(255, 83, 30)
                        ), EffectBrush.BrushType.Linear, EffectBrush.BrushWrap.Repeat)
                        {
                            Start = new PointF(0, -0.5f),
                            Center = new PointF(0, 0),
                            End = new PointF(1, 1),
                        }
                    }
                }
            })
        ];
    }
}