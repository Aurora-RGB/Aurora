using System.Drawing;
using AuroraRgb.Settings.Overrides;
using Common.Utils;
using Newtonsoft.Json;

namespace AuroraRgb.Settings.Layers;

public partial class LayerHandlerProperties2Color : LayerHandlerProperties
{

    [JsonProperty("_SecondaryColor")]
    [LogicOverridable("Secondary Color")]
    [LayerProperty]
    public partial Color SecondaryColor { get; set; }

    public override void Default()
    {
        base.Default();
        SecondaryColor = CommonColorUtils.GenerateRandomColor();
    }
}