using AuroraRgb.Profiles;
using AuroraRgb.Utils;
using MemoryAccessProfiles.Profiles.CloneHero.GSI;

namespace MemoryAccessProfiles.Profiles.CloneHero;

public class CloneHero : Application
{
    public CloneHero()
        : base(new LightEventConfig(global::AuroraRgb.ObjectFactories.CreateLightEventFactories(typeof(CloneHeroProfile), typeof(Control_CloneHero),
            gameStateType: typeof(GameState_CloneHero),
            lightEvent: static application => new GameEvent_CloneHero(application)))
        {
            Name = "Clone Hero", ID = "clonehero",
            ProcessNames = ["Clone Hero.exe"],
            IconURI = "Resources/ch_128x128.png"
        })
    {
        PointerUpdateUtils.MarkAppForUpdate("CloneHero");
    }
}