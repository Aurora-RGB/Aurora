using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Settings.Overrides;
using AuroraRgb.Utils;
using Common.Utils;
using Newtonsoft.Json;

namespace AuroraRgb.Settings.Layers
{
    public partial class GradientFillLayerHandlerProperties : LayerHandlerProperties2Color
    {
        private LayerEffectConfig _gradientConfig;

        [JsonProperty("_GradientConfig")]
        [LogicOverridable("Gradient")]
        public LayerEffectConfig GradientConfig
        {
            get => Logic?._GradientConfig ?? _gradientConfig;
            set => _gradientConfig = value;
        }

        public bool? _FillEntireKeyboard { get; set; }

        [JsonIgnore]
        public bool FillEntireKeyboard => Logic?._FillEntireKeyboard ?? _FillEntireKeyboard ?? false;

        public override void Default()
        {
            base.Default();
            _gradientConfig = new LayerEffectConfig(CommonColorUtils.GenerateRandomColor(), CommonColorUtils.GenerateRandomColor()) { AnimationType = AnimationType.None };
            _FillEntireKeyboard = false;
        }
    }

    [LogicOverrideIgnoreProperty("_PrimaryColor")]
    [LogicOverrideIgnoreProperty("SecondaryColor")]
    public class GradientFillLayerHandler : LayerHandler<GradientFillLayerHandlerProperties>, ILayerEditorSource
    {
        public GradientFillLayerHandler() : base("GradientFillLayer")
        {
        }

        private static readonly LayerEditorDefinition Definition = new(
            new LayerEditorColumn(
                LayerEditorField.For("Gradient", (GradientFillLayerHandlerProperties properties) => properties.GradientConfig.Brush)
                    with { GradientPresets = true },
                LayerEditorField.For("Effect Speed", (GradientFillLayerHandlerProperties properties) => properties.GradientConfig.Speed)
                    with { Number = new(1, 10, 0.25) { Slider = true, Format = "x {0:0.##}" } },
                LayerEditorField.For("Fill entire keyboard canvas", (GradientFillLayerHandlerProperties properties) => properties._FillEntireKeyboard)),
            new LayerEditorColumn(
                LayerEditorField.For("Affected Keys", (GradientFillLayerHandlerProperties properties) => properties._Sequence)
                    with { RecordingTag = "SolidColorLayer" }));

        public LayerEditorDefinition GetEditorDefinition() => Definition;

        public override EffectLayer Render(IGameState gamestate)
        {
            //Get current color
            Properties.GradientConfig.ShiftAmount += (Time.GetMillisecondsSinceEpoch() - Properties.GradientConfig.LastEffectCall) / 1000.0f * 5.0f * Properties.GradientConfig.Speed;
            Properties.GradientConfig.ShiftAmount %= Effects.Canvas.BiggestSize;
            Properties.GradientConfig.LastEffectCall = Time.GetMillisecondsSinceEpoch();

            var selectedColor = Properties.GradientConfig.Brush.GetColorSpectrum().GetColorAt(Properties.GradientConfig.ShiftAmount, Effects.Canvas.BiggestSize);

            if (Properties.FillEntireKeyboard)
                EffectLayer.FillOver(selectedColor);
            else
                EffectLayer.Set(Properties.Sequence, selectedColor);

            return EffectLayer;
        }
    }
}
