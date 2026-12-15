namespace AuroraRgb.Profiles.Osu;

public class Osu : Application {

    public Osu() : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(OsuProfile), typeof(Control_Osu),
        gameStateType: typeof(GSI.GameState_Osu))) {
        Name = "Osu!",
        ID = "osu",
        ProcessNames = new[] { "osu!.exe" },
        IconURI = "Resources/osu_256x256.png"
    }) { }
}