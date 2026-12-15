using AuroraRgb.Settings;
using AuroraRgb.Settings.Layers;

namespace AuroraRgb.Profiles.Guild_Wars_2;

public class GW2 : Application
{
    public GW2() : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(GW2Profile), typeof(Control_GW2),
        settingsType: typeof(FirstTimeApplicationSettings))) {
        Name = "Guild Wars 2",
        ID = "GW2",
        ProcessNames = ["gw2.exe", "gw2-64.exe"],
        IconURI = "Resources/gw2_48x48.png"
    })
    {
        AllowLayer<WrapperLightsLayerHandler>();
    }
}