using System.IO;
using System.Threading.Tasks;
using AuroraRgb.Profiles.CSGO.Layers;
using AuroraRgb.Settings;
using AuroraRgb.Utils.Steam;

namespace AuroraRgb.Profiles.CSGO;

public class CSGO : GsiApplication
{
    public CSGO()
        : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(CSGOProfile), typeof(ControlCsgo),
            gameStateType: typeof(GSI.GameStateCsgo),
            settingsType: typeof(NewJsonApplicationSettings))) {
            Name = "CS2",
            ID = "csgo",
            AppID = "730",
            ProcessNames = ["csgo.exe", "cs2.exe"],
            IconURI = "Resources/cs2.png"
        })
    {
        AllowLayer<CSGOKillIndicatorLayerHandler>();
        AllowLayer<CSGOBackgroundLayerHandler>();
        AllowLayer<CSGOBombLayerHandler>();
        AllowLayer<CSGOBurningLayerHandler>();
        AllowLayer<CSGOTypingIndicatorLayerHandler>();
        AllowLayer<CSGOWinningTeamLayerHandler>();
        AllowLayer<CSGODeathLayerHandler>();
    }

    protected override async Task<bool> DoInstallGsi()
    {
        return await SteamUtils.InstallGsiFile(
            730,
            Path.Combine("game", "csgo", "cfg", "gamestate_integration_aurora.cfg"),
            await EmbeddedResource_Profiles_CSGO_GSI.gamestate_integration_aurora_cfg.ReadAllBytesAsync()
        );
    }
}
