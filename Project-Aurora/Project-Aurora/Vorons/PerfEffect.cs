// Voron Scripts - PerformanceEffect
// v1.0-beta.8
// https://github.com/VoronFX/Aurora
// Copyright (C) 2016 Voronin Igor <Voron.exe@gmail.com>

using System;
using System.Collections.Concurrent;
using System.Drawing;
using System.Linq;
using System.Threading;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Settings;
using AuroraRgb.Utils;
using AuroraRgb.Vorons.Mathos.Parser;
using Common.Devices;
using Raiqub.Generators.EnumUtilities;

namespace AuroraRgb.Vorons;

public class PerformanceEffect : IEffectScript
{
    [EnumGenerator]
    internal enum EffectType
    {
        AllAtOnce = 0,
        Progressive = 1,
        ProgressiveGradual = 2,
        CycledGradientShift = 3
    }

    private readonly record struct CircleGradientKey(
        ColorSpectrum Gradient, PerformanceCounterManager.IntervalPerformanceCounter Counter,
        float BaseSpeed, float FullSpeed);

    private readonly record struct CircleGradientState(float Shift, long Timestamp);

    private const string ValueSourceProperty = "Value source";
    private const string ValueExpressionProperty = "Value expression";
    private const string GradientProperty = "Gradient";
    private const string KeysProperty = "Keys or Freestyle";
    private const string EffectTypeProperty = "Effect type";
    private const string OverloadEnabledProperty = "Enable Overload Blinking";
    private const string OverloadStartProperty = "Overload Start Threshold";
    private const string OverloadFullProperty = "Overload Full Threshold";
    private const string OverloadSpeedProperty = "Overload Blinking Speed";
    private const string OverloadColorProperty = "Overload Blinking Color";
    private const string BaseSpeedProperty = "Cycled Gradient Shift Base Speed";
    private const string FullSpeedProperty = "Cycled Gradient Shift Full Speed";

    private static readonly MathParser MathParser = new();
    private static readonly Lock MathParserLock = new();
    private static readonly ConcurrentDictionary<string, ColorSpectrum> Gradients = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<CircleGradientKey, CircleGradientState> CircleShiftStates = new();

    private static readonly string EffectTypeDescription = string.Join(Environment.NewLine,
        EffectTypeFactory.GetValues().Select(type => $"{(int)type} - {type.ToStringFast()}"));

    private static readonly string[] ValueSourceDescriptions =
    [
        "Enter any valid Aurora Internal or Windows performance counter for your system in format \"Category | Name | Instance\".",
        "List of all available Windows counters can be found in Performance Monitor.",
        "All Aurora Internal counters are listed below:"
    ];

    private static readonly string GradientDescription =
        "Gradient that is used for effect. Separate color points with \"|\"." + Environment.NewLine +
        "Optionally set point position with \"@\" symbol.";

    private readonly BitmapEffectLayer _effectLayer;

    public string ID => "Voron Scripts - PerfEffect - v1.0-beta.6";
    public VariableRegistry Properties { get; } = new();

    public PerformanceEffect()
    {
        Properties.RegProp(KeysProperty, new KeySequence([DeviceKeys.G6, DeviceKeys.G7, DeviceKeys.G8, DeviceKeys.G9]));
        Properties.RegProp(EffectTypeProperty, (long)EffectType.ProgressiveGradual, EffectTypeDescription,
            (long)EffectType.AllAtOnce, (long)EffectType.CycledGradientShift);

        var registeredCounters = PerformanceCounterManager.InternalRegisteredCounters
            .Select(key => $"{key.Category} | {key.Counter} | {key.Instance}")
            .Order(StringComparer.CurrentCulture);

        Properties.RegProp(ValueSourceProperty, "Processor | % Processor Time | _Total",
            string.Join(Environment.NewLine, ValueSourceDescriptions.Concat(registeredCounters)));
        Properties.RegProp(ValueExpressionProperty, "x",
            "Math expression that is used to normalize raw value. \"x\" is the raw value. Normalized value should be in 0-100 range.");
        Properties.RegProp(GradientProperty, "#FF00FF00 | #FFFFA500 | #FFFF0000", GradientDescription);

        Properties.RegProp(OverloadEnabledProperty, true, "Last gradient color will blink when value reaches overload threshold level");
        Properties.RegProp(OverloadStartProperty, 95L, "Blinking start be visible when value reaches this level", 0L, 100L);
        Properties.RegProp(OverloadFullProperty, 100L, "Blinking will be fully visible when value reaches this level", 0L, 100L);
        Properties.RegProp(OverloadSpeedProperty, 1000L, "Speed of CoreOverload blinking in (ms)", 10L, 10000L);
        Properties.RegProp(OverloadColorProperty, new RealColor(Color.Black));
        Properties.RegProp(BaseSpeedProperty, 0L, "Cycled gradient shifting speed at 0%", -1000L, 1000L);
        Properties.RegProp(FullSpeedProperty, 100L, "Cycled gradient shifting speed at 100%", -1000L, 1000L);

        _effectLayer = new BitmapEffectLayer(ID, true);
    }

    public object UpdateLights(VariableRegistry properties, IGameState? state = null)
    {
        var keys = properties.GetVariable<KeySequence>(KeysProperty);
        var effectType = (EffectType)properties.GetVariable<long>(EffectTypeProperty);
        var counter = PerformanceCounterManager.GetCounter(properties.GetString(ValueSourceProperty));
        var gradient = Gradients.GetOrAdd(properties.GetString(GradientProperty), ScriptHelper.StringToSpectrum);

        _effectLayer.Clear();
        var value = NormalizeValue(counter.GetValue() / 100f, properties.GetString(ValueExpressionProperty));
        var time = Time.GetMillisecondsSinceEpoch();
        var blinking = properties.GetVariable<bool>(OverloadEnabledProperty);
        var renderedGradient = blinking || effectType == EffectType.CycledGradientShift
            ? new ColorSpectrum(gradient)
            : gradient;

        if (blinking)
        {
            ApplyOverloadBlink(renderedGradient, properties, value, time);
        }

        var percentEffectType = effectType switch
        {
            EffectType.AllAtOnce => PercentEffectType.AllAtOnce,
            EffectType.Progressive or EffectType.CycledGradientShift => PercentEffectType.Progressive,
            EffectType.ProgressiveGradual => PercentEffectType.Progressive_Gradual,
            _ => throw new InvalidOperationException($"Unknown performance effect type: {effectType}")
        };

        if (effectType == EffectType.CycledGradientShift)
        {
            var baseSpeed = properties.GetVariable<long>(BaseSpeedProperty) / 100f;
            var fullSpeed = properties.GetVariable<long>(FullSpeedProperty) / 100f;
            var speed = value * Math.Abs(baseSpeed - fullSpeed) + baseSpeed;
            var gradientState = CircleShiftStates.AddOrUpdate(
                new CircleGradientKey(gradient, counter, baseSpeed, fullSpeed),
                static (_, args) => new CircleGradientState(0, args.Time),
                static (_, previous, args) => new CircleGradientState(
                    (previous.Shift + (args.Time - previous.Timestamp) * args.Speed / 1000f) % 1f, args.Time),
                (Time: time, Speed: speed));

            renderedGradient.Shift(gradientState.Shift);
            value = 1;
        }

        _effectLayer.PercentEffect(renderedGradient, keys, value, percentEffectType: percentEffectType);
        return _effectLayer;
    }

    private static float NormalizeValue(float value, string expression)
    {
        if (expression == "x")
        {
            return Math.Clamp(value, 0f, 1f);
        }

        lock (MathParserLock)
        {
            MathParser.LocalVariables["x"] = (decimal)value;
            return Math.Clamp((float)MathParser.Parse(expression), 0f, 1f);
        }
    }

    private static void ApplyOverloadBlink(ColorSpectrum gradient, VariableRegistry properties, float value, long time)
    {
        var speed = properties.GetVariable<long>(OverloadSpeedProperty);
        if (speed <= 0)
        {
            return;
        }

        var start = properties.GetVariable<long>(OverloadStartProperty);
        var full = properties.GetVariable<long>(OverloadFullProperty);
        var startFraction = start / 100f;
        var fullFraction = full / 100f;
        float level;
        if (start == full)
        {
            level = value >= fullFraction ? 1f : 0f;
        }
        else
        {
            level = Math.Clamp((value - startFraction) / (fullFraction - startFraction), 0f, 1f);
        }

        var phase = time % speed * 2f / speed;
        level *= Math.Abs(1f - phase);

        var overloadColor = properties.GetVariable<RealColor>(OverloadColorProperty).GetDrawingColor();
        gradient.SetColorAt(1, ColorUtils.BlendColors(gradient.GetColorAt(1), overloadColor, level));
    }
}
