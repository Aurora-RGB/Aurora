using AuroraRgb.Settings;
using AuroraRgb.Settings.Layers;

namespace AuroraRgb.Profiles.XCOM;

public class XCOM : Application
{
    public XCOM()
        : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(XCOMProfile), typeof(Control_XCOM),
            settingsType: typeof(FirstTimeApplicationSettings))) {
            Name = "XCOM: Enemy Unknown",
            ID = "XCOM", ProcessNames = ["xcomgame.exe"],
            IconURI = "Resources/xcom_64x64.png"
        })
    {
        AllowLayer<WrapperLightsLayerHandler>();
    }
}