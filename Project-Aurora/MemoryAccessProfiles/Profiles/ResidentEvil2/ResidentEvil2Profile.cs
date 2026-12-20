using System.Drawing;
using AuroraRgb.Settings;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Settings.Overrides.Logic;
using AuroraRgb.Settings.Overrides.Logic.Boolean;

namespace MemoryAccessProfiles.Profiles.ResidentEvil2;

public class ResidentEvil2Profile : ApplicationProfile
{
    public ResidentEvil2Profile() : base()
    {
            
    }

    public override void Reset()
    {
        base.Reset();
        Layers = new System.Collections.ObjectModel.ObservableCollection<Layer>()
        {
            new Layer("Rank Indicator", new Layers.ResidentEvil2RankLayerHandler()),
            new Layer("Poison Indicator", new SolidColorLayerHandler{
                Properties = new LayerHandlerProperties
                {
                    StoredPrimaryColor = Color.FromArgb(255, 128, 0, 128),
                    StoredSequence = new KeySequence(new FreeFormObject(0, 140, 840, 80))
                }
            }, new OverrideLogicBuilder().SetDynamicBoolean(nameof(LayerHandlerProperties.StoredEnabled), new BooleanGSIBoolean("Player/Poison"))),
            new Layer("Status Indicator", new Layers.ResidentEvil2HealthLayerHandler())
        };
    }
}