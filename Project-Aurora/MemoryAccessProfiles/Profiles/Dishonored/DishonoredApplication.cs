using AuroraRgb.Profiles;
using AuroraRgb.Utils;
using MemoryAccessProfiles.Profiles.Dishonored.GSI;

namespace MemoryAccessProfiles.Profiles.Dishonored;

public class Dishonored : Application
{
    public Dishonored()
        : base(new LightEventConfig(global::AuroraRgb.ObjectFactories.CreateLightEventFactories(typeof(DishonoredProfile), typeof(Control_Dishonored),
            gameStateType: typeof(GameState_Dishonored),
            lightEvent: static application => new GameEvent_Dishonored(application)))
        {
            Name = "Dishonored",
            ID = "Dishonored",
            ProcessNames = ["Dishonored.exe"],
            IconURI = "Resources/dh_128x128.png"
        })
    {
        PointerUpdateUtils.MarkAppForUpdate("Dishonored");
    }
}