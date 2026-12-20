using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using AuroraRgb.Profiles;
using AuroraRgb.Settings.Layers;
using Debounce.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AuroraRgb.Settings;

public partial class ScriptSettings : ObservableObject
{
    [ObservableProperty]
    public partial bool Enabled { get; set; }

    [JsonIgnore]
    [ObservableProperty]
    public partial bool ExceptionHit { get; set; }

    [JsonIgnore]
    [ObservableProperty]
    public partial Exception? Exception { get; set; }

    partial void OnEnabledChanged(bool value)
    {
        if (!value) return;
        ExceptionHit = false;
        Exception = null;
    }
}

[UsedImplicitly(ImplicitUseKindFlags.InstantiatedWithFixedConstructorSignature, ImplicitUseTargetFlags.WithInheritors)]
public abstract partial class ApplicationProfile : ObservableObject, IDisposable
{
    private static int _backupFileNumber;

    [ObservableProperty]
    public partial string ProfileName { get; set; }
    [ObservableProperty]
    public partial Keybind TriggerKeybind { get; set; }
    [JsonIgnore]
    [ObservableProperty]
    public partial string ProfileFilepath { get; set; }
    [ObservableProperty]
    public partial Dictionary<string, ScriptSettings> ScriptSettings { get; set; }
    [ObservableProperty]
    public partial ObservableCollection<Layer> Layers { get; set; }
    [ObservableProperty]
    public partial ObservableCollection<Layer> OverlayLayers { get; set; }

    private string? _savePath;
    private readonly Debouncer _saveDebouncer;
    private readonly object _saveLock = new();
    private bool _deleted;


    protected ApplicationProfile()
    {
        _saveDebouncer = new Debouncer(() =>
        {
            lock (_saveLock)
            {
                // A queued save may run after the profile has been deleted.
                if (!_deleted)
                    SaveProfile().GetAwaiter().GetResult();
            }
        }, 850);
        
        Reset();
    }

    public virtual void Reset()
    {
        Layers = [];
        OverlayLayers = [];
        ScriptSettings = new Dictionary<string, ScriptSettings>();
        TriggerKeybind = new Keybind();
    }

    public void SetApplication(Application app)
    {
        foreach (var l in Layers)
            l.SetProfile(app);

        foreach (var l in OverlayLayers)
            l.SetProfile(app);
    }

    public void SaveProfile(string path)
    {
        lock (_saveLock)
        {
            if (_deleted)
                return;
            _savePath = path;
        }
        _saveDebouncer.Debounce();
    }

    internal void DeleteProfileFile()
    {
        lock (_saveLock)
        {
            // Wait for any in-progress save, then prevent all subsequent saves.
            File.Delete(ProfileFilepath);
            _deleted = true;
        }
    }

    private async Task SaveProfile()
    {
        try
        {
            var settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.Auto };
            var content = JsonConvert.SerializeObject(this, Formatting.Indented, settings);

            Directory.CreateDirectory(Path.GetDirectoryName(_savePath!));
            if (File.Exists(_savePath!))
            {
                var backupFile = _savePath! + ".bk" + _backupFileNumber++;
                // move current save to preserve it
                File.Move(_savePath!, backupFile);
                // write new save to supposed location
                await File.WriteAllTextAsync(_savePath!, content, Encoding.UTF8);
                // write successful, delete backup
                File.Delete(backupFile);
            }
            else
            {
                await File.WriteAllTextAsync(_savePath!, content, Encoding.UTF8);
            }
        }
        catch (Exception exc)
        {
            Global.logger.Error(exc, "Exception Saving Profile: {Path}", _savePath!);
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }
        foreach (var l in Layers)
            l.Dispose();

        foreach (var l in OverlayLayers)
            l.Dispose();
    }
}
