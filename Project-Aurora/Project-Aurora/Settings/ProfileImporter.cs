using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Utils;
using AuroraRgb.Utils.Json;
using Newtonsoft.Json;
using Application = AuroraRgb.Profiles.Application;

namespace AuroraRgb.Settings;

public static class ProfileImporter
{

    /// <summary>
    /// Imports a file from disk as a profile into the given application.
    /// </summary>
    /// <param name="filepath">The full filepath of the file to import.</param>
    public static void ImportProfile(this Application app, string filepath)
    {
        var fn = filepath.ToLowerInvariant();

        if (fn.EndsWith(".json"))
            app.ImportJson(filepath);
    }

    /// <summary>
    /// Imports a json profile into the given application.
    /// </summary>
    private static void ImportJson(this Application app, string filepath)
    {
        try
        {
            // Attempt to read and deserialize the profile
            var json = File.ReadAllText(filepath, Encoding.UTF8);
            var jsonSerializerSettings = new JsonSerializerSettings
            {
                ObjectCreationHandling = ObjectCreationHandling.Replace,
                TypeNameHandling = TypeNameHandling.Auto,
                TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
                SerializationBinder = new AuroraSerializationBinder(),
                Converters = [
                    new ObservableCollectionJsonConverter(),
                    new EnumConverter(),
                    new SingleToDoubleConverter(),
                    new OverrideTypeConverter(),
                    new TypeAnnotatedObjectConverter(),
                    new ObjectDictionaryJsonConverterAdapter(),
                    new StringDictionaryJsonConverterAdapter(),
                    new SingleDictionaryJsonConverterAdapter(),
                    new DoubleDictionaryJsonConverterAdapter<dynamic>(),
                    new SortedDictionaryAdapter(),
                    new VariableRegistryDictionaryConverter(),
                    new UltimateListJsonConverter(),
                ],
            };
            var inProf = (ApplicationProfile)JsonConvert.DeserializeObject(json, app.Profile.GetType(), jsonSerializerSettings)!;

            // Imported shortcuts can activate a profile even while it is not selected.
            // Require explicit consent before enabling them; default to importing only the lighting.
            var triggerKeybind = new Keybind();
            if (Environment.UserInteractive && inProf.TriggerKeybind is { } importedKeybind &&
                importedKeybind.ToArray() is { Length: > 0 } keys)
            {
                var conflict = app.Profiles.Any(profile =>
                    profile.TriggerKeybind?.ToArray().SequenceEqual(keys) == true);
                var message = $"This profile includes the profile-switching shortcut {importedKeybind}. "
                              + "It can activate the profile while another profile is selected.";
                if (conflict)
                    message += "\n\nThis shortcut is already assigned in this application. It will cycle matching profiles.";

                message += "\n\nEnable this shortcut? You can also assign it later in the profile settings.";
                if (MessageBox.Show(message, "Import profile shortcut", MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                    triggerKeybind = importedKeybind.Clone();
            }

            // Create a new profile on the current application (so that profiles can be imported from different applications)
            var newProf = app.AddNewProfile(inProf.ProfileName);
            newProf.TriggerKeybind = triggerKeybind;

            // Copy any valid layers from the read profile to the new one
            void ImportLayers(ObservableCollection<Layer> source, ICollection<Layer> target)
            {
                target.Clear();
                foreach (var layer in source)
                {
                    if (!app.IsAllowedLayer(layer.Handler.GetType())) continue;

                    var newL = (Layer)layer.Clone();
                    target.Add(newL);
                    newL.SetProfile(app);
                }
            }
            ImportLayers(inProf.Layers, newProf.Layers);
            ImportLayers(inProf.OverlayLayers, newProf.OverlayLayers);

            // Force a save to write the new profile to disk in the appdata dir
            app.SaveProfiles();
        }
        catch (Exception ex)
        {
            Global.logger.Error(ex, "Profile import error:");
            MessageBox.Show("Error importing the profile: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}