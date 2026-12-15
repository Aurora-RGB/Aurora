using AuroraRgb.Profiles.LeagueOfLegends.GSI;
using AuroraRgb.Profiles.LeagueOfLegends.Layers;

namespace AuroraRgb.Profiles.LeagueOfLegends;

public class LoL : Application
{
    public LoL()
        : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(LoLGSIProfile), typeof(Control_LoL),
            gameStateType: typeof(GameState_LoL),
            lightEvent: static application => new GameEventLoL(application))) {
            Name = "League of Legends",
            ID = "league_of_legends",
            ProcessNames = ["league of legends.exe"],
            IconURI = "Resources/leagueoflegends_48x48.png"
        })
    {
        AllowLayer<LoLBackgroundLayerHandler>();
    }
}