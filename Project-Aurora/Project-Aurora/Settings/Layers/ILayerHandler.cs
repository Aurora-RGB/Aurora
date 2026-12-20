using System;
using System.Threading.Tasks;
using System.Windows.Controls;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;

namespace AuroraRgb.Settings.Layers;

public interface ILayerHandler: IDisposable
{
    Task<UserControl> Control { get; }

    LayerHandlerProperties Properties { get; set; }

    bool EnableExclusionMask { get; }
    bool? StoredEnableExclusionMask { get; set; }

    KeySequence ExclusionMask { get; }
    KeySequence StoredExclusionMask { get; set; }

    double Opacity { get; }
    double? StoredOpacity { get; set; }

    EffectLayer Render(IGameState gameState);

    EffectLayer PostRenderFX(EffectLayer layerRender);

    void SetApplication(Application profile);
    void SetGameState(IGameState gamestate);

    Type GetEffectLayerType();
    bool HighResource();
}