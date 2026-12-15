using AuroraRgb.Profiles.ETS2;
using AuroraRgb.Profiles.ETS2.GSI;
using AuroraRgb.Profiles.ETS2.Layers;
using AuroraRgb.Settings;

namespace AuroraRgb.Profiles.ATS;

public class ATS : Application {

    // American Truck Simulator uses the same engine and telemetry DLL as Euro Truck Simulator 2, so
    // we will just use ETS2's classes and layers etc.

    public ATS() : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(ETS2Profile), typeof(Control_ATS),
        gameStateType: typeof(GameState_ETS2),
        settingsType: typeof(FirstTimeApplicationSettings),
        lightEvent: static application => new GameEvent_ETS2(application, "amtrucks"))) {
        Name = "American Truck Simulator",
        ID = "ats",
        AppID = "270880",
        ProcessNames = ["amtrucks.exe"],
        IconURI = "Resources/ats_64x64.png"
    }) {
        AllowLayer<ETS2BlinkerLayerHandler>();
        AllowLayer<ETS2BeaconLayerHandler>();
    }
}