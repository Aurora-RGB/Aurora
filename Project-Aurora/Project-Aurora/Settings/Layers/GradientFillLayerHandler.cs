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

        [JsonProperty("_GradientConfig")]
        [LogicOverridable("Gradient")]
        [LayerProperty]
        public partial LayerEffectConfig GradientConfig { get; set; }

        [JsonProperty("_FillEntireKeyboard")]
        [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(FillEntireKeyboard))]
        public partial bool? StoredFillEntireKeyboard { get; set; }

        [JsonIgnore]
        public bool FillEntireKeyboard => Logic?.FillEntireKeyboard ?? StoredFillEntireKeyboard ?? false;

        public override void Default()
        {
            base.Default();
            _gradientConfig = new LayerEffectConfig(CommonColorUtils.GenerateRandomColor(), CommonColorUtils.GenerateRandomColor()) { AnimationType = AnimationType.None };
            StoredFillEntireKeyboard = false;
        }
    }

    [LogicOverrideIgnoreProperty(nameof(LayerHandlerProperties.StoredPrimaryColor))]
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
                LayerEditorField.For("Fill entire keyboard canvas", (GradientFillLayerHandlerProperties properties) => properties.StoredFillEntireKeyboard)),
            new LayerEditorColumn(
                LayerEditorField.For("Affected Keys", (GradientFillLayerHandlerProperties properties) => properties.StoredSequence)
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
