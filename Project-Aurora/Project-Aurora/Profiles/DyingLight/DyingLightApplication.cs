using AuroraRgb.Settings;
using AuroraRgb.Settings.Layers;

namespace AuroraRgb.Profiles.DyingLight;

public class DyingLight : Application
{
    public DyingLight()
        : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(DyingLightProfile), typeof(Control_DyingLight),
            settingsType: typeof(FirstTimeApplicationSettings))) {
            Name = "Dying Light",
            ID = "DyingLight",
            ProcessNames = ["DyingLightGame.exe"],
            IconURI = "Resources/dl_128x128.png"
        })
    {
        AllowLayer<WrapperLightsLayerHandler>();
    }
}