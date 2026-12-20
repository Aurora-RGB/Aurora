using System;
using System.Drawing;
using System.Windows.Forms;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Utils;
using AuroraRgb.Settings.Layers.Editor;
using Common.Utils;
using Newtonsoft.Json;

namespace AuroraRgb.Settings.Layers
{
    public partial class LockColourLayerHandlerProperties : LayerHandlerProperties2Color
    {

        [JsonProperty("_ToggledKey")]
        [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(ToggledKey))]
        public partial Keys? StoredToggledKey { get; set; }

        [JsonIgnore]
        public Keys ToggledKey => (Logic?.ToggledKey ?? StoredToggledKey) ?? 0;

        [JsonProperty("_Pulse")]
        [LayerProperty(Stored = true, NotifyPropertyChangedFor = nameof(Pulse))]
        public partial bool? StoredPulse { get; set; }

        [JsonIgnore]
        public bool Pulse => (Logic?.Pulse ?? StoredPulse) ?? false;

        public override void Default()
        {
            base.Default();
            StoredToggledKey = Keys.CapsLock;
            StoredPulse = false;
            SecondaryColor = Color.FromArgb(0, 0, 0, 0);
        }
    }

    [Obsolete("This layer is obselete and has been replaced by the Overrides system.")]
    public class LockColourLayerHandler : LayerHandler<LockColourLayerHandlerProperties>, ILayerEditorSource
    {
        public LockColourLayerHandler() : base("LockColourLayer - Deprecated")
        {
        }

        private static readonly LayerEditorDefinition Definition = new(
            new LayerEditorColumn(
                LayerEditorField.For("Off Color", (LockColourLayerHandlerProperties properties) => properties.StoredPrimaryColor),
                LayerEditorField.For("On Color", (LockColourLayerHandlerProperties properties) => properties.SecondaryColor),
                LayerEditorField.For("Pulse", (LockColourLayerHandlerProperties properties) => properties.StoredPulse),
                LayerEditorField.For("Lock Key", (LockColourLayerHandlerProperties properties) => properties.StoredToggledKey)
                    with { Choices = [Keys.CapsLock, Keys.NumLock, Keys.Scroll] }),
            new LayerEditorColumn(
                LayerEditorField.For("Lock Colour Affected Keys", (LockColourLayerHandlerProperties properties) => properties.StoredSequence)
                    with { RecordingTag = "Lock Colour Affected Keys" }));

        public LayerEditorDefinition GetEditorDefinition() => Definition;

        public override EffectLayer Render(IGameState gamestate)
        {
            Color clr;

            if (System.Windows.Forms.Control.IsKeyLocked(Properties.ToggledKey))
            {
                clr = Properties.PrimaryColor;

                if (!Properties.Pulse)
                {
                    EffectLayer.Set(Properties.Sequence, clr);
                    return EffectLayer;
                }

                var d = Math.Pow(Math.Sin(Time.GetMillisecondsSinceEpoch() % 1500L / 1500.0D * Math.PI), 2);
                clr = CommonColorUtils.MultiplyColorByScalar(clr, d);
            }
            else
                clr = Properties.SecondaryColor;

            EffectLayer.Set(Properties.Sequence, clr);
            return EffectLayer;
        }
    }
}
