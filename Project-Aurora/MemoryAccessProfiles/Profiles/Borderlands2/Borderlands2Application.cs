using AuroraRgb.Profiles;
using AuroraRgb.Utils;
using MemoryAccessProfiles.Profiles.Borderlands2.GSI;

namespace MemoryAccessProfiles.Profiles.Borderlands2;

public class Borderlands2 : Application
{
    public Borderlands2()
        : base(new LightEventConfig(global::AuroraRgb.ObjectFactories.CreateLightEventFactories(typeof(Borderlands2Profile), typeof(Control_Borderlands2),
            gameStateType: typeof(GameState_Borderlands2),
            lightEvent: static application => new GameEvent_Borderlands2(application)))
        {
            Name = "Borderlands 2",
            ID = "borderlands2",
            ProcessNames = ["borderlands2.exe"],
            IconURI = "Resources/Borderlands2_256x256.png"
        })
    {
        PointerUpdateUtils.MarkAppForUpdate("Borderlands2");
    }
}