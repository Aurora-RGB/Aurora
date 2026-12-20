using System;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using AuroraRgb.Profiles;
using AuroraRgb.Utils;
using CommunityToolkit.Mvvm.ComponentModel;
using Xceed.Wpf.Toolkit;

namespace AuroraRgb.Settings.Overrides.Logic;

/// <summary>
/// Evaluatable that detects when the value of the given numeric evaluatable changes by a particular amount.
/// <para>Can be used in conjunction with the <see cref="BooleanExtender"/> to make the 'true' last longer than a single eval tick.</para>
/// </summary>
[Evaluatable("Number Change Detector", category: EvaluatableCategory.Maths)]
public partial class NumericChangeDetector : BoolEvaluatable
{
    private const long BufferTime = 160;

    private double? _lastValue;
    private long _lastChangeTime;

    public NumericChangeDetector() { }
    public NumericChangeDetector(Evaluatable<double> eval, bool detectRising = true, bool detectFalling = true, double threshold = 0) {
        Evaluatable = eval;
        DetectRising = detectRising;
        DetectFalling = detectFalling;
        DetectionThreshold = threshold;
    }

    [ObservableProperty]
    public partial Evaluatable<double> Evaluatable { get; set; } = EvaluatableDefaults.Get<double>();
    [ObservableProperty]
    public partial bool DetectRising { get; set; } = true;
    [ObservableProperty]
    public partial bool DetectFalling { get; set; } = true;
    [ObservableProperty]
    public partial double DetectionThreshold { get; set; }

    public override Visual GetControl() => new StackPanel()
        .WithChild(new Control_EvaluatablePresenter { EvalType = typeof(double) }
            .WithBinding(Control_EvaluatablePresenter.ExpressionProperty, this, nameof(Evaluatable), BindingMode.TwoWay))
        .WithChild(new CheckBox { Content = "Trigger on increase" }
            .WithBinding(CheckBox.IsCheckedProperty, this, nameof(DetectRising)))
        .WithChild(new CheckBox { Content = "Trigger on decrease" }
            .WithBinding(CheckBox.IsCheckedProperty, this, nameof(DetectFalling)))
        .WithChild(new DockPanel { LastChildFill = true }
            .WithChild(new Label { Content = "Change required", VerticalAlignment = System.Windows.VerticalAlignment.Center }, Dock.Left)
            .WithChild(new DoubleUpDown { Minimum = 0 }
                .WithBinding(DoubleUpDown.ValueProperty, this, nameof(DetectionThreshold))));

    protected override bool Execute(IGameState gameState) {
        var val = Evaluatable.EvaluateDouble(gameState);
        var @out = false;
        if (_lastValue.HasValue) {
            // If threshold is 0, we want it to be true on any change, so we can't use >= (as this will always be true). We also can't use > as this means a
            // threshold of 1 would not trigger on change 5 -> 6. By making it the smallest possible double when it's 0, it means that any change is detected
            // but 0 won't be - exactly what we want.
            var threshold = DetectionThreshold == 0 ? double.Epsilon : DetectionThreshold;
            var delta = _lastValue.Value - val;
            @out = (DetectRising && delta <= -threshold) || (DetectFalling && delta >= threshold);
        }

        if (@out)
        {
            _lastChangeTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }
        _lastValue = val;
        return @out || DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - _lastChangeTime < BufferTime;
    }
        
    public override Evaluatable<bool> Clone() => new NumericChangeDetector
    {
        Evaluatable = Evaluatable.Clone(), DetectRising = DetectRising, DetectFalling = DetectFalling, DetectionThreshold = DetectionThreshold
    };
}


/// <summary>
/// Evaluatable that detects when a boolean value changes.
/// </summary>
[Evaluatable("Boolean Change Detector", category: EvaluatableCategory.Logic)]
public partial class BooleanChangeDetector : BoolEvaluatable {

    private const long BufferTime = 160;

    private bool? _lastValue;
    private long _lastChangeTime;

    public BooleanChangeDetector() { }
    public BooleanChangeDetector(Evaluatable<bool> eval) : this(eval, true, true) { }
    public BooleanChangeDetector(Evaluatable<bool> eval, bool detectTrue = true, bool detectFalse = true) {
        Evaluatable = eval;
        DetectTrue = detectTrue;
        DetectFalse = detectFalse;
    }

    [ObservableProperty]
    public partial Evaluatable<bool> Evaluatable { get; set; } = EvaluatableDefaults.Get<bool>();
    [ObservableProperty]
    public partial bool DetectTrue { get; set; } = true;
    [ObservableProperty]
    public partial bool DetectFalse { get; set; } = true;

    public override Visual GetControl() => new StackPanel()
        .WithChild(new Control_EvaluatablePresenter { EvalType = typeof(bool) }
            .WithBinding(Control_EvaluatablePresenter.ExpressionProperty, this, nameof(Evaluatable), BindingMode.TwoWay))
        .WithChild(new CheckBox { Content = "Trigger on become true" }
            .WithBinding(CheckBox.IsCheckedProperty, this, nameof(DetectTrue)))
        .WithChild(new CheckBox { Content = "Trigger on become false" }
            .WithBinding(CheckBox.IsCheckedProperty, this, nameof(DetectFalse)));

    protected override bool Execute(IGameState gameState) {
        var val = Evaluatable.EvaluateBool(gameState);
        var result = (val  && _lastValue == false  && DetectTrue) // Result is true if: the next value is true, the old value was false and we are detecting true
                     || (!val && _lastValue == true && DetectFalse); // Or the next value is false, the old value was true and we are detecting false

        if (result)
        {
            _lastChangeTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }
        _lastValue = val;
        return result || DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - _lastChangeTime < BufferTime;
    }

    public override Evaluatable<bool> Clone() => new BooleanChangeDetector { Evaluatable = Evaluatable.Clone(), DetectTrue = DetectTrue, DetectFalse = DetectFalse };
}