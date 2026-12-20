using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using AuroraRgb.EffectsEngine;
using AuroraRgb.EffectsEngine.Animations;
using AuroraRgb.Modules;
using AuroraRgb.Modules.Inputs;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Settings.Overrides;
using AuroraRgb.Settings.Overrides.Logic;
using Common.Devices;
using Newtonsoft.Json;
using Raiqub.Generators.EnumUtilities;

namespace AuroraRgb.Settings.Layers;

public partial class AnimationLayerHandlerProperties : LayerHandlerProperties2Color
{
    [JsonProperty("_AnimationMix")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(AnimationMix))]
    public partial AnimationMix StoredAnimationMix { get; set; }

    [JsonIgnore]
    public AnimationMix AnimationMix => Logic?.AnimationMix ?? StoredAnimationMix;

    [JsonProperty("_forceKeySequence")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(ForceKeySequence))]
    public partial bool? StoredForceKeySequence { get; set; }

    [JsonIgnore]
    public bool ForceKeySequence => Logic?.ForceKeySequence ?? StoredForceKeySequence ?? false;

    [JsonProperty("_scaleToKeySequenceBounds")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(ScaleToKeySequenceBounds))]
    public partial bool? StoredScaleToKeySequenceBounds { get; set; }

    [JsonIgnore]
    public bool ScaleToKeySequenceBounds => Logic?.ScaleToKeySequenceBounds ?? StoredScaleToKeySequenceBounds ?? false;

    [JsonProperty("_AnimationDuration")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(AnimationDuration))]
    public partial float? StoredAnimationDuration { get; set; }

    [JsonIgnore]
    public float AnimationDuration => Logic?.AnimationDuration ?? StoredAnimationDuration ?? 0.0f;

    [JsonProperty("_AnimationRepeat")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(AnimationRepeat))]
    public partial int? StoredAnimationRepeat { get; set; }

    [JsonIgnore]
    public int AnimationRepeat => Logic?.AnimationRepeat ?? StoredAnimationRepeat ?? 0;

    [JsonIgnore]
    public AnimationTriggerMode TriggerMode => Logic?.TriggerMode ?? StoredTriggerMode ?? AnimationTriggerMode.AlwaysOn;
    [JsonProperty("_TriggerMode")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(TriggerMode))]
    public partial AnimationTriggerMode? StoredTriggerMode { get; set; }

    [JsonIgnore]
    public AnimationStackMode StackMode => Logic?.StackMode ?? StoredStackMode ?? AnimationStackMode.Ignore;
    [JsonProperty("_StackMode")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(StackMode))]
    public partial AnimationStackMode? StoredStackMode { get; set; }

    [JsonProperty("_TriggerPath")]
    [LayerProperty(FallbackMember = nameof(VariablePath.Empty))]
    public partial VariablePath TriggerPath { get; set; }

    [JsonIgnore]
    public IEvaluatable EvaluatableTrigger => Logic?.EvaluatableTrigger ?? StoredEvaluatableTrigger;
    [JsonProperty("_EvaluatableTrigger")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(EvaluatableTrigger))]
    public partial IEvaluatable StoredEvaluatableTrigger { get; set; }

    [JsonIgnore]
    public bool TriggerAnyKey => Logic?.TriggerAnyKey ?? StoredTriggerAnyKey ?? false;
    [JsonProperty("_TriggerAnyKey")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(TriggerAnyKey))]
    public partial bool? StoredTriggerAnyKey { get; set; }

    [JsonIgnore]
    public KeySequence TriggerKeySequence => Logic?.TriggerKeySequence ?? StoredTriggerKeySequence ?? new KeySequence();
    [JsonProperty("_TriggerKeySequence")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(TriggerKeySequence))]
    public partial KeySequence StoredTriggerKeySequence { get; set; }

    [JsonIgnore]
    public bool KeyTriggerTranslate => Logic?.KeyTriggerTranslate ?? StoredKeyTriggerTranslate ?? false;
    [JsonProperty("_KeyTriggerTranslate")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(KeyTriggerTranslate))]
    public partial bool? StoredKeyTriggerTranslate { get; set; }

    [JsonIgnore]
    public bool WhileKeyHeldTerminateRunning => Logic?.WhileKeyHeldTerminateRunning ?? StoredWhileKeyHeldTerminateRunning ?? false;
    [JsonProperty("_WhileKeyHeldTerminateRunning")]
    [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(WhileKeyHeldTerminateRunning))]
    public partial bool? StoredWhileKeyHeldTerminateRunning { get; set; }

    public override void Default() {
        base.Default();
        StoredAnimationMix = new AnimationMix();
        StoredForceKeySequence = false;
        StoredScaleToKeySequenceBounds = false;
        StoredAnimationDuration = 1;
        StoredAnimationRepeat = 0;
        StoredTriggerMode = AnimationTriggerMode.AlwaysOn;
        StoredStackMode = AnimationStackMode.Ignore;
        TriggerPath = VariablePath.Empty;
        StoredTriggerKeySequence = new KeySequence();
        StoredTriggerAnyKey = false;
        StoredKeyTriggerTranslate = false;
        StoredWhileKeyHeldTerminateRunning = false;
    }
}

[LogicOverrideIgnoreProperty("PrimaryColor")]
[LogicOverrideIgnoreProperty("SecondaryColor")]
public sealed class AnimationLayerHandler() : LayerHandler<AnimationLayerHandlerProperties, BitmapEffectLayer>("Animation Layer"), ILayerEditorSource
{
    private readonly List<RunningAnimation> _runningAnimations = [];
    private readonly Stopwatch _animTimeStopwatch = new();
    private bool _alwaysOnHasPlayed; // A dedicated variable has to be used to make 'Always On' work with the repeat count since the logic has changed
    private double _previousTriggerDoubleValue; // Used for tracking when a numeric gamestate value changes
    private bool _previousTriggerBoolValue; // Used for tracking when a boolean gamestate value changes
    private readonly HashSet<DeviceKeys> _pressedKeys = []; // A list of pressed keys. Used to ensure that the key down event only fires for each key when it first goes down, not as it's held

    protected override async Task Initialize()
    {
        await base.Initialize();

        // Listen for key events for the key-based triggers
        (await InputsModule.InputEvents).KeyDown += InputEvents_KeyDown;
        (await InputsModule.InputEvents).KeyUp += InputEvents_KeyUp;
    }

    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            new LayerEditorPanel("Animation",
                LayerEditorField.For("Duration (seconds)", (AnimationLayerHandlerProperties properties) => properties.StoredAnimationDuration)
                    with { Number = new(0.1, 1024, 0.1) },
                LayerEditorField.For("Repeat Times", (AnimationLayerHandlerProperties properties) => properties.StoredAnimationRepeat)
                    with { Number = new(0, 1024, 1) }),
            new LayerEditorPanel("Keys",
                LayerEditorField.For("Display Only on Key Sequence keys", (AnimationLayerHandlerProperties properties) => properties.StoredForceKeySequence),
                LayerEditorField.For("Scale to Key Sequence bounds", (AnimationLayerHandlerProperties properties) => properties.StoredScaleToKeySequenceBounds),
                LayerEditorField.For("Affected Keys", (AnimationLayerHandlerProperties properties) => properties.StoredSequence)
                    with { RecordingTag = "SolidColorLayer" })),
        new LayerEditorColumn(
            new LayerEditorCustomSection("AnimationTrigger")));

    public LayerEditorDefinition GetEditorDefinition() => Definition;

    public override bool HighResource()
    {
        return true;
    }

    public override void Dispose()
    {
        InputsModule.InputEvents.Result.KeyDown -= InputEvents_KeyDown;
        InputsModule.InputEvents.Result.KeyUp -= InputEvents_KeyUp;

        base.Dispose();
    }

    public override EffectLayer Render(IGameState gamestate)
    {
        var frameAnimations = new List<RunningAnimation>(_runningAnimations);

        // Calculate elapsed time since last Render call
        var dt = _animTimeStopwatch.ElapsedMilliseconds;
        _animTimeStopwatch.Restart();

        // Update all running animations.
        frameAnimations.ForEach(anim => {
            anim.currentTime += dt / 1000f;
            if (Properties.AnimationRepeat > 0)
                anim.playTimes += (int)(anim.currentTime / Properties.AnimationDuration);
            anim.currentTime %= Properties.AnimationDuration;
        });

        // Remove any animations that have completed their play times
        if (Properties.AnimationRepeat > 0)
        {
            frameAnimations.RemoveAll(ra => ra.playTimes >= Properties.AnimationRepeat);
            _runningAnimations.RemoveAll(ra => ra.playTimes >= Properties.AnimationRepeat);
        }

        // Check to see if the gamestate will cause any animations to trigger
        CheckTriggers(gamestate);

        EffectLayer.Clear();
        var affectedRegion = Rectangle.Truncate(Properties.Sequence.GetAffectedRegion());
        // Render each playing animation.
        frameAnimations.ForEach(anim => {
            // Default values for the destination rect (the area that the canvas is drawn to) and animation offset
            PointF offset = Properties.KeyTriggerTranslate ? anim.offset : PointF.Empty;

            // When ScaleToKeySequenceBounds is true, additional calculations are needed on the destRect and offset:
            if (Properties.ScaleToKeySequenceBounds && !affectedRegion.IsEmpty) {
                // If we are scaling to key sequence bounds, we need to adapt the offset of the pressed key so that it
                // remains where it is after the bound - scaling operation.
                // Let's consider only 1 dimension (X) for now since it makes it easier to think about. The scaling process
                // is: the whole canvas width is scaled down to the width of the affected region, and then it offset by the
                // X of the affected region. To have a point that remains the same, we need to reposition it when it's being
                // used on the canvas, therefore this process needs to be inverted: 1.take the original offset of X and
                // subtract the affected region's X, thereby giving us the distance from the edge of the affected region to
                // the offset; 2. scale this up to counter-act the down-scaling done, so we calculate the change in scale off
                // the canvas by dividing canvas width by the affected region's width; 3.multiply these two numbers together
                // and that's our new X offset.
                // This probably makes no sense and I'll forget how it works immediately, but hopefully it helps a little in
                // future if this code ever needs to be revised. It's embarassing how long it took to work this equation out.
                offset.X = (offset.X - affectedRegion.X) * (Effects.Canvas.Width / affectedRegion.Width);
                offset.Y = (offset.Y - affectedRegion.Y) * (Effects.Canvas.Height / affectedRegion.Height);
            }

            // Draw the animation to a temporary canvas
            var g = EffectLayer.GetGraphics();
            Properties.AnimationMix.Draw(g, anim.currentTime, offset);
        });

        if (Properties.ForceKeySequence)
            EffectLayer.OnlyInclude(Properties.Sequence);

        return EffectLayer;
    }

    /// <summary>
    /// Checks the current gamestate and checks if the animation layer should be triggered.
    /// Note will also have the side-effect of updating _previousTriggerValue so this should not be called
    /// more than once per frame.
    /// </summary>
    private void CheckTriggers(IGameState gamestate) {
        if (Properties.TriggerMode == AnimationTriggerMode.AlwaysOn) {
            // Should return true if it has not already been played OR it is allowed to repeat indefinately
            // Should also not try to get a value from the state
            if (Properties.AnimationRepeat == 0)
                StartAnimation(); // Always true if infinite repeats
            else if (!_alwaysOnHasPlayed) {
                _alwaysOnHasPlayed = true; // True if it has not been played
                StartAnimation();
            }

            // Handling for key-based triggers
        } else if (Properties.TriggerMode == AnimationTriggerMode.WhileKeyHeld) {
            // If we are in "while held down" mode, check to see if any of the keys pressed do not currently
            // have an animation with them as the assigned key. If not, create trigger it
            foreach (var key in _pressedKeys.Where(k => !_runningAnimations.Any(a => a.assignedKey == k)))
                StartAnimation(key);

            // Handling for numeric value change based triggers
        } else if (IsTriggerNumericValueBased(Properties.TriggerMode) || IsTriggerEvaluatableNumericValueBased(Properties.TriggerMode)) {
            // Evaluate the evaluatable or the game state path and retrieve the double
            var resolvedTriggerValue = IsTriggerEvaluatableNumericValueBased(Properties.TriggerMode)
                ? ((Evaluatable<double>)Properties.EvaluatableTrigger)?.EvaluateDouble(gamestate) ?? 0 // Evaluatable may be null, so we need to account for that
                : gamestate.GetNumber(Properties.TriggerPath);

            // Check to see if a gamestate value change should trigger the animation
            switch (Properties.TriggerMode) {
                case AnimationTriggerMode.OnChange:
                case AnimationTriggerMode.OnEvaluatableChange:
                    if (resolvedTriggerValue != _previousTriggerDoubleValue)
                        StartAnimation();
                    break;
                case AnimationTriggerMode.OnHigh:
                case AnimationTriggerMode.OnEvaluatableHigh:
                    if (resolvedTriggerValue > _previousTriggerDoubleValue)
                        StartAnimation();
                    break;
                case AnimationTriggerMode.OnLow:
                case AnimationTriggerMode.OnEvaluatableLow:
                    if (resolvedTriggerValue < _previousTriggerDoubleValue)
                        StartAnimation();
                    break;
            }
            _previousTriggerDoubleValue = resolvedTriggerValue;

            // Handling for boolean value based triggers
        } else {
            // Evaluatable the boolean, either as an evaluatable or a game state variable.
            var resolvedTriggerValue = IsTriggerEvaluatableBooleanValueBased(Properties.TriggerMode)
                ? ((Evaluatable<bool>)Properties.EvaluatableTrigger)?.EvaluateBool(gamestate) ?? false // Evaluatable may be null, so we need to account for that
                : gamestate.GetBool(Properties.TriggerPath);

            switch (Properties.TriggerMode) {
                case AnimationTriggerMode.OnTrue:
                case AnimationTriggerMode.OnEvaluatableTrue:
                    if (resolvedTriggerValue && !_previousTriggerBoolValue)
                        StartAnimation();
                    break;
                case AnimationTriggerMode.OnFalse:
                case AnimationTriggerMode.OnEvaluatableFalse:
                    if (!resolvedTriggerValue && _previousTriggerBoolValue)
                        StartAnimation();
                    break;
                case AnimationTriggerMode.WhileTrue:
                case AnimationTriggerMode.WhileEvaluatableTrue:
                    if (resolvedTriggerValue && _runningAnimations.Count == 0)
                        StartAnimation();
                    break;
            }
            _previousTriggerBoolValue = resolvedTriggerValue;
        }
    }

    /// <summary>
    /// Triggers a new animation to play depending on the StackMode setting.
    /// </summary>
    /// <param name="targetKey">The key to center the animation around.</param>
    private void StartAnimation(DeviceKeys targetKey = default(DeviceKeys)) {
        RunningAnimation anim = null; // Store a reference to the new animation (or the restarted one)
        if (_runningAnimations.Count == 0)
            // If there are no running animations, we will always start a new one
            _runningAnimations.Add(anim = new RunningAnimation());

        else if (Properties.TriggerMode != AnimationTriggerMode.AlwaysOn) // Ignore stack/reset when animation is always on
            // If there are already running animations, exactly what happens depends on StackMode
            switch (Properties.StackMode) {
                case AnimationStackMode.Reset: anim = _runningAnimations[0].Reset(); break;
                case AnimationStackMode.Stack: _runningAnimations.Add(anim = new RunningAnimation()); break;
            }

        // If a new animation has been started or an existing one restarted, and we are translating based on key press
        // assign the target ket to the animation to allow it to calculate the offset.
        if (anim != null)
            anim.assignedKey = targetKey;
    }

    public override void SetApplication(Application profile) {
        // Check to ensure the property specified actually exists
        if (profile != null && !string.IsNullOrWhiteSpace(Properties.TriggerPath.GsiPath) && !profile.ParameterLookup.IsValidParameter(Properties.TriggerPath.GsiPath))
            Properties.TriggerPath = VariablePath.Empty;

        base.SetApplication(profile);
    }

    /// <summary>
    /// Event handler for when keys are pressed.
    /// </summary>
    private void InputEvents_KeyDown(object? sender, KeyboardKeyEventArgs e) {
        // Skip handler if not waiting for a key-related trigger to save memory/CPU time
        if (!IsTriggerKeyBased(Properties.TriggerMode)) return;

        // If triggering on any key or the pressed key is in the trigger list AND the pressed key has not already been handled (i.e. it's not being held)
        if ((Properties.TriggerAnyKey || Properties.TriggerKeySequence.Keys.Contains(e.GetDeviceKey())) && !_pressedKeys.Contains(e.GetDeviceKey())) {
            // Start an animation if trigger is for 'press' event
            if (Properties.TriggerMode == AnimationTriggerMode.OnKeyPress)
                StartAnimation(e.GetDeviceKey());
            // Mark it as handled
            _pressedKeys.Add(e.GetDeviceKey());
        }
    }

    /// <summary>
    /// Event handler for when keys are released.
    /// </summary>
    private void InputEvents_KeyUp(object? sender, KeyboardKeyEventArgs e) {
        // Skip handler if not waiting for a key-related trigger to save memory/CPU time
        if (!IsTriggerKeyBased(Properties.TriggerMode)) return;

        // If the pressed list contains the now released key (ensures we don't trigger on a key not in the sequence)
        if (_pressedKeys.Contains(e.GetDeviceKey())) {
            // Start animation if trigger is for 'release' event
            if (Properties.TriggerMode == AnimationTriggerMode.OnKeyRelease)
                StartAnimation(e.GetDeviceKey());
            // Remove it from the pressed keys so it can be re-detected by the KeyDown event handler
            _pressedKeys.Remove(e.GetDeviceKey());
        }

        // If we are in "while key held" mode and the user wishes to immediately terminate animations for a key when that key
        // is released (instead of letting the animation finish first), remove any animations assigned to the given key.
        if ((Properties.TriggerMode == AnimationTriggerMode.OnKeyPress || Properties.TriggerMode == AnimationTriggerMode.WhileKeyHeld) && Properties.WhileKeyHeldTerminateRunning)
            _runningAnimations.RemoveAll(anim => anim.assignedKey == e.GetDeviceKey());
    }

    /// <summary>
    /// Returns true if the given AnimationTrigger mode is a numeric gamestate value-related trigger (OnHigh, OnLow or OnChange)
    /// </summary>
    public static bool IsTriggerNumericValueBased(AnimationTriggerMode m) => new[] { AnimationTriggerMode.OnHigh, AnimationTriggerMode.OnLow, AnimationTriggerMode.OnChange }.Contains(m);

    /// <summary>
    /// Returns true if the given AnimationTrigger mode is a boolean gamestate value-related trigger (OnTrue, OnFalse or WhileTrue)
    /// </summary>
    public static bool IsTriggerBooleanValueBased(AnimationTriggerMode m) => new[] { AnimationTriggerMode.OnTrue, AnimationTriggerMode.OnFalse, AnimationTriggerMode.WhileTrue }.Contains(m);

    /// <summary>
    /// Returns true if the given AnimationTrigger mode is a key-related trigger (OnKeyPress or OnKeyRelease)
    /// </summary>
    public static bool IsTriggerKeyBased(AnimationTriggerMode m) => new[] { AnimationTriggerMode.OnKeyPress, AnimationTriggerMode.OnKeyRelease, AnimationTriggerMode.WhileKeyHeld }.Contains(m);

    /// <summary>
    /// Returns true if the given AnimationTrigger mode is an IEvaluatable numeric value-related trigger (OnEvaluatableHigh, OnEvaluatableLow or OnEvaluatableChange)
    /// </summary>
    public static bool IsTriggerEvaluatableNumericValueBased(AnimationTriggerMode m) => new[] { AnimationTriggerMode.OnEvaluatableHigh, AnimationTriggerMode.OnEvaluatableLow, AnimationTriggerMode.OnEvaluatableChange }.Contains(m);

    /// <summary>
    /// Returns true if the given AnimationTrigger mode is an IEvaluatable boolean value-related trigger (OnEvaluatableTrue, OnEvaluatableFalse or WhileEvaluatableTrue)
    /// </summary>
    public static bool IsTriggerEvaluatableBooleanValueBased(AnimationTriggerMode m) => new[] { AnimationTriggerMode.OnEvaluatableTrue, AnimationTriggerMode.OnEvaluatableFalse, AnimationTriggerMode.WhileEvaluatableTrue }.Contains(m);

    /// <summary>
    /// A tiny data class just to store information about
    /// currently running animations.
    /// </summary>
    class RunningAnimation {
        public float currentTime = 0;
        public int playTimes = 0;
        public DeviceKeys assignedKey = DeviceKeys.NONE;
        public PointF offset => assignedKey == DeviceKeys.NONE ? PointF.Empty : Effects.Canvas.GetRectangle(assignedKey).Center;

        public RunningAnimation Reset() {
            currentTime = 0;
            playTimes = 0;
            return this;
        }
    }
}

/// <summary>
/// An enum of the possible ways for an animation to trigger.
/// </summary>
[EnumGenerator]
public enum AnimationTriggerMode {
    [Category("Standard")] [Description("Always on (disable trigger)")] AlwaysOn,

    [Category("Numeric State Variable")] [Description("On increase")] OnHigh,
    [Category("Numeric State Variable")] [Description("On decrease")] OnLow,
    [Category("Numeric State Variable")] [Description("On change")] OnChange,

    [Category("Boolean State Variable")] [Description("On become true")] OnTrue,
    [Category("Boolean State Variable")] [Description("On become false")] OnFalse,
    [Category("Boolean State Variable")] [Description("While true")] WhileTrue,

    [Category("Keyboard Input")] [Description("On press")] OnKeyPress,
    [Category("Keyboard Input")] [Description("On release")] OnKeyRelease,
    [Category("Keyboard Input")] [Description("While held")] WhileKeyHeld,

    // New modes making use of the new IEvaluatables. Would like to have removed the
    // above ones however that would break existing profiles.
    [Category("Numeric Evaluation (Advanced)")] [Description("On increase")] OnEvaluatableHigh,
    [Category("Numeric Evaluation (Advanced)")] [Description("On decrease")] OnEvaluatableLow,
    [Category("Numeric Evaluation (Advanced)")] [Description("On change")] OnEvaluatableChange,

    [Category("Boolean Evaluation (Advanced)")] [Description("On become true")] OnEvaluatableTrue,
    [Category("Boolean Evaluation (Advanced)")] [Description("On become false")] OnEvaluatableFalse,
    [Category("Boolean Evaluation (Advanced)")] [Description("While true")] WhileEvaluatableTrue,
}

/// <summary>
/// An enum dictating what should happen if a trigger happens while
/// an animation is already in progress.
/// </summary>
[EnumGenerator]
public enum AnimationStackMode {
    [Description("Ignore")] Ignore,
    [Description("Restart")] Reset,
    [Description("Play multiple")] Stack
}