using System.Collections.Generic;
using System.Linq;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles.Generic;

namespace AuroraRgb.Profiles.Generic_Application;

public class Event_GenericApplication(Application application) : GameEvent_Generic(application)
{
    public override void UpdateLights(EffectFrame frame)
    {
        if (Application.Profile is not GenericApplicationProfile settings) return;

        var layers = new Queue<EffectLayer>();
        var timeLayers = settings.Layers;

        foreach (var layer in timeLayers.Reverse().ToArray())
        {
            if (layer.Enabled)
                layers.Enqueue(layer.Render(GameState));
        }

        frame.AddLayers(layers.ToArray());
    }
}