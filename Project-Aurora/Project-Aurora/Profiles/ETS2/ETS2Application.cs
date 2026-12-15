using AuroraRgb.Profiles.ETS2.Layers;
using AuroraRgb.Settings;

namespace AuroraRgb.Profiles.ETS2;

public class ETS2 : Application {

    public ETS2() : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(ETS2Profile), typeof(Ets2),
        gameStateType: typeof(GSI.GameState_ETS2),
        settingsType: typeof(FirstTimeApplicationSettings),
        lightEvent: static application => new GameEvent_ETS2(application, "eurotrucks2"))) {
        Name = "Euro Truck Simulator 2",
        ID = "ets2",
        AppID = "227300",
        ProcessNames = ["eurotrucks2.exe"],
        IconURI = "Resources/ets2_64x64.png"
    }) {

        AllowLayer<ETS2BlinkerLayerHandler>();
        AllowLayer<ETS2BeaconLayerHandler>();
    }
}