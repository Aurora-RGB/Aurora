using AuroraRgb.Settings;

namespace AuroraRgb.Profiles.Witcher3;

public class Witcher3 : Application
{
    public Witcher3()
        : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(Witcher3Profile), typeof(Control_Witcher3),
            gameStateType: typeof(GSI.GameStateWitcher3),
            settingsType: typeof(FirstTimeApplicationSettings),
            lightEvent: static application => new GameEventWitcher3(application)))
        {
            Name = "The Witcher 3",
            ID = "Witcher3",
            ProcessNames = ["Witcher3.exe"],
            IconURI = "Resources/Witcher3_256x256.png"
        })
    {
        AllowLayer<Layers.Witcher3BackgroundLayerHandler>();
    }
}