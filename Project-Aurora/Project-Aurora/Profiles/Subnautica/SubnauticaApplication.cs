namespace AuroraRgb.Profiles.Subnautica;

public class Subnautica : Application {

    public Subnautica() : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(SubnauticaProfile), typeof(Control_Subnautica),
        gameStateType: typeof(GSI.GameStateSubnautica)))
    {
        Name = "Subnautica",
        ID = "subnautica",
        AppID = "264710",
        ProcessNames = new[] { "Subnautica.exe" },
        IconURI = "Resources/Subnautica.png"
    })
    { }        
}