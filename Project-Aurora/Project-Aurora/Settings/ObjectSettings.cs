using System;
using System.IO;
using System.Threading.Tasks;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace AuroraRgb.Settings;

public abstract class ObjectSettings<T>(Type settingsType, Func<T> createSettings) where T : class
{
    protected abstract string SettingsSavePath { get; }
    public T? Settings { get; private set; }

    public async Task SaveSettings()
    {
        var settings = Settings ?? CreateSettings();

        var dir = Path.GetDirectoryName(SettingsSavePath);
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        var retries = 5;
        while (retries-- > 0)
        {
            try
            {
                var json = JsonSerializer.Serialize(settings, settings.GetType(), SettingsJsonContext.Default);
                await File.WriteAllTextAsync(SettingsSavePath, json);
                return;
            }
            catch (IOException ioException)
            {
                Global.logger.Error(ioException, "Unable to save settings to {SettingsSavePath}", SettingsSavePath);
                await Task.Delay(500);
            }
        }
    }

    /// <summary>A method that is called immediately after the settings being created. Can be overriden to provide specalized handling.</summary>
    protected virtual void SettingsCreateHook(T settings) { }

    protected virtual async Task LoadSettings()
    {
        if (File.Exists(SettingsSavePath))
        {
            try
            {
                string json;
                using (var streamReader = new StreamReader(SettingsSavePath))
                {
                    json = await streamReader.ReadToEndAsync();
                }
                Settings = (T?)JsonSerializer.Deserialize(json, settingsType, SettingsJsonContext.Default);
            }
            catch (Exception exc)
            {
                Global.logger.Error(exc, "Exception occured while loading \\\"{Name}\\\" Settings", GetType().Name);
            }
        }
        if (Settings is null)
            CreateSettings();
    }

    private T CreateSettings()
    {
        var settings = createSettings();
        Settings = settings;
        SettingsCreateHook(settings);
        return settings;
    }
}