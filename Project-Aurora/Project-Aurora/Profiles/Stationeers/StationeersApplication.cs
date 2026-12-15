using AuroraRgb.Profiles.Stationeers.GSI;
using AuroraRgb.Settings;

namespace AuroraRgb.Profiles.Stationeers;

public class Stationeers : Application {

    public Stationeers() : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(StationeersProfile), typeof(Control_Stationeers),
        gameStateType: typeof(GameStateStationeers)))
    {
        Name = "Stationeers",
        ID = "stationeers",
        AppID = "544550",
        ProcessNames = ["rocketstation.exe"],
        IconURI = "Resources/Stationeers.png"
    })
    { }        
}