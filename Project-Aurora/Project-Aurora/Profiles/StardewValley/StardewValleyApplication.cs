namespace AuroraRgb.Profiles.StardewValley;

public class StardewValley : Application {
    public StardewValley() : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(StardewValleyProfile), typeof(Control_StardewValley),
        gameStateType: typeof(GSI.GameStateStardewValley)))
    {
        Name = "Stardew Valley SMAPI",
        ID = "stardew_valley",
        AppID = "413150",
        ProcessNames = new[] { "StardewModdingAPI.exe" },
        IconURI = "Resources/stardew_valley_32x32.png"
    })
    {
    }
}