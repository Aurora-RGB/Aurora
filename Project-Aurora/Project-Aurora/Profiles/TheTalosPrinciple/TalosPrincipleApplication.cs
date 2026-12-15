using AuroraRgb.Settings;
using AuroraRgb.Settings.Layers;

namespace AuroraRgb.Profiles.TheTalosPrinciple;

public class TalosPrinciple : Application
{
    public TalosPrinciple()
        : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(TalosPrincipleProfile), typeof(Control_TalosPrinciple),
            settingsType: typeof(FirstTimeApplicationSettings))) {
            Name = "The Talos Principle",
            ID = "the_talos_principle",
            ProcessNames = ["talos.exe", "talos_unrestricted.exe"],
            IconURI = "Resources/talosprinciple_64x64.png"
        })
    {
        AllowLayer<WrapperLightsLayerHandler>();
    }
}