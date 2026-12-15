namespace AuroraRgb.Profiles.Slime_Rancher;

public class Slime_Rancher : Application {

    public Slime_Rancher() : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(SlimeRancherProfile), typeof(Control_Slime_Rancher),
        gameStateType: typeof(GSI.GameStateSlimeRancher)))
    {
        Name = "Slime Rancher",
        ID = "slime_rancher",
        AppID = "433340",
        ProcessNames = new[] { "SlimeRancher.exe" },
        IconURI = "Resources/Slime_Rancher.png"
    })
    { }        
}