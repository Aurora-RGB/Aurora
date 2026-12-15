using AuroraRgb.Profiles;
using AuroraRgb.Utils;
using MemoryAccessProfiles.Profiles.ResidentEvil2.GSI;
using MemoryAccessProfiles.Profiles.ResidentEvil2.Layers;

namespace MemoryAccessProfiles.Profiles.ResidentEvil2;

public class ResidentEvil2 : Application
{
    public ResidentEvil2()
        : base(new LightEventConfig(global::AuroraRgb.ObjectFactories.CreateLightEventFactories(typeof(ResidentEvil2Profile), typeof(Control_ResidentEvil2),
            gameStateType: typeof(GameState_ResidentEvil2),
            lightEvent: static application => new GameEvent_ResidentEvil2(application))) {
            Name = "Resident Evil 2",
            ID = "residentevil2",
            ProcessNames = ["re2.exe"],
            IconURI = "Resources/re2_256x256.png"
        })
    {
        PointerUpdateUtils.MarkAppForUpdate("ResidentEvil2");
        AllowLayer<ResidentEvil2HealthLayerHandler>();
        AllowLayer<ResidentEvil2RankLayerHandler>();
    }
}