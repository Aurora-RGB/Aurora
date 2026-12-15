using AuroraRgb.EffectsEngine;

namespace AuroraRgb.Profiles.Desktop;

public sealed class Event_Desktop(Application application) : LightEvent(application)
{
    public override void UpdateLights(EffectFrame frame)
    {
        if (Application.Profile is not { } profile) return;
        var appLayers = profile.Layers;
        // Iterate through the layers in reverse order to ensure that the topmost layers are rendered last
        for (var i = appLayers.Count - 1; i >= 0; i--)
        {
            var layer = appLayers[i];
            if (layer.Enabled)
                frame.AddLayer(layer.Render(GameState));
        }
    }

    public override void SetGameState(IGameState newGameState)
    {

    }
}