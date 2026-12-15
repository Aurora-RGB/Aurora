using AuroraRgb;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Settings;

namespace MemoryAccessProfiles;

public class PluginMain : IPlugin
{
    public string ID { get; private set; } = "MemoryAccessProfiles";

    public string Title { get; private set; } = "Memory Access Profiles";

    public string Author { get; private set; } = "Aurora-RGB";

    public Version Version { get; private set; } = new Version(0, 1);

    private IPluginHost pluginHost;
    public IPluginHost PluginHost { get { return pluginHost; }
        set {
            pluginHost = value;
            //Add stuff to the plugin manager
        }
    }

    private readonly List<Application> _profiles = ObjectFactories.Applications.Values
        .Select(create => create())
        .ToList();

    public void ProcessManager(object manager)
    {
        if (manager is not LightingStateManager lightingStateManager) return;
        
        // Register all Application types in the assembly
        foreach (var inst in _profiles)
            lightingStateManager.ApplicationManager.RegisterEvent(inst);
    }
}