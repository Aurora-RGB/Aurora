using AuroraRgb.Profiles.EliteDangerous.Layers;

namespace AuroraRgb.Profiles.EliteDangerous;

public class EliteDangerous : Application
{
    public EliteDangerous()
        : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(EliteDangerousProfile), typeof(Control_EliteDangerous),
            gameStateType: typeof(GSI.GameState_EliteDangerous),
            settingsType: typeof(EliteDangerousSettings),
            lightEvent: static application => new GameEvent_EliteDangerous(application)))
        {
            Name = "Elite: Dangerous",
            ID = "EliteDangerous",
            ProcessNames = ["EliteDangerous64.exe"],
            IconURI = "Resources/elite_dangerous_256x256.png"
        })
    {

        AllowLayer<EliteDangerousBackgroundLayerHandler>();
        AllowLayer<EliteDangerousKeyBindsLayerHandler>();
        AllowLayer<EliteDangerousAnimationLayerHandler>();
    }
}