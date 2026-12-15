using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AuroraRgb.Settings;
using AuroraRgb.Settings.Layers;

namespace AuroraRgb.Profiles.Generic_Application;

public class GenericApplication : Application
{
    public override ImageSource Icon
    {
        get
        {
            if (icon != null) return icon;
            var iconPath = Path.Combine(GetProfileFolderPath(), "icon.png");

            if (File.Exists(iconPath))
            {
                var memStream = new MemoryStream(File.ReadAllBytes(iconPath));
                var b = new BitmapImage();
                b.BeginInit();
                b.StreamSource = memStream;
                b.EndInit();

                icon = b;
            }
            else
                icon = new BitmapImage(new Uri(@"Resources/unknown_app_icon.png", UriKind.Relative));

            return icon;
        }
    }

    public GenericApplication(string processName) : base(new LightEventConfig(ObjectFactories.CreateLightEventFactories(typeof(GenericApplicationProfile), typeof(Control_GenericApplication),
        settingsType: typeof(GenericApplicationSettings),
        lightEvent: static application => new Event_GenericApplication(application))) {
        Name = "Generic Application",
        ID = processName,
        ProcessNames = [processName],
        Priority = 10,
    })
    {
        AllowLayer<WrapperLightsLayerHandler>();
    }

    protected override async Task LoadSettings()
    {
        await base.LoadSettings();

        if (Settings is not GenericApplicationSettings genericApplicationSettings) return;
        
        var additionalProcessNames = genericApplicationSettings.AdditionalProcesses;
        if (additionalProcessNames.Length != 0)
        {
            if (additionalProcessNames[0] != Config.ProcessNames[0])
            {
                Config.ProcessNames = Config.ProcessNames.Concat(additionalProcessNames).ToArray();
            }
            else
            {
                Config.ProcessNames = additionalProcessNames;
            }
        }
    }

    public override string GetProfileFolderPath()
    {
        return Path.Combine(Global.AppDataDirectory, "AdditionalProfiles", Config.ID);
    }

}