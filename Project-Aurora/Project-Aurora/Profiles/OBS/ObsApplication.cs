namespace AuroraRgb.Profiles.OBS;

public class ObsApplication : Application
{
    public ObsApplication() : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(ObsProfile), typeof(ControlObs),
        gameStateType: typeof(GameStateObs),
        lightEvent: static application => new GameEventObs(application)))
    {
        Name = "OBS Studio",
        ID = "ObsStudio",
        ProcessNames = ["obs64.exe", "obs32.exe"],
        IconURI = "Resources/obs.png",
        EnableByDefault = false,
    })
    {
    }
}