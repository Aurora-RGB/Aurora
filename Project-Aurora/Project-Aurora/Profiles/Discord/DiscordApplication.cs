using AuroraRgb.Profiles.Discord.Layers;

namespace AuroraRgb.Profiles.Discord;

public class Discord : Application
{
    public Discord() : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(DiscordProfile), typeof(Control_Discord),
        gameStateType: typeof(GSI.GameStateDiscord)))
    {
        Name = "Discord",
        ID = "discord",
        ProcessNames = ["Discord.exe", "DiscordPTB.exe", "DiscordCanary.exe"],
        IconURI = "Resources/betterdiscord.png",
        EnableByDefault = false
    })
    {
        AllowLayer<DiscordVoiceActivityLayerHandler>();
    }
}