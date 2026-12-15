namespace AuroraRgb.Profiles.Desktop;

public class Desktop() : Application(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(DesktopProfile), typeof(Control_Desktop),
    gameStateType: typeof(DesktopState),
    lightEvent: static application => new Event_Desktop(application)))
{
    Name = "Desktop",
    ID = "desktop",
    IconURI = "Resources/desktop_icon.png"
});

public partial class DesktopState : GameState;