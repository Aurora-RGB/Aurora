using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using AuroraRgb.Modules.AudioCapture;
using AuroraRgb.Settings.Overrides.Logic;
using AuroraRgb.Utils;
using Common.Devices;
using CommunityToolkit.Mvvm.ComponentModel;
using Newtonsoft.Json;
using PropertyChanged;
using Serilog.Events;
using Raiqub.Generators.EnumUtilities;

namespace AuroraRgb.Settings;

[EnumGenerator]
public enum AuroraProcessPriority
{
    EfficiencyMode,
    Normal,
    High,
}

public enum SavedWindowState
{
    Normal = 0,
    Minimized = 1,
    Maximized = 2,
}

[JsonObject]
[DoNotNotify]
public partial class Configuration : ObservableObject, IAuroraConfig
{
    public static readonly string ConfigFile = Path.Combine(Global.AppDataDirectory, "Config.json");

    [JsonIgnore]
    public string ConfigPath => ConfigFile;

    [JsonProperty("close_on_exception")]
    [ObservableProperty]
    public partial bool CloseProgramOnException { get; set; } = true;

    [JsonProperty("allow_wrappers_in_background")]
    [ObservableProperty]
    public partial bool AllowWrappersInBackground { get; set; } = true;

    [ObservableProperty]
    public partial bool AllowTransparency { get; set; } = true;
    [ObservableProperty]
    public partial bool ChromaDisableDeviceControl { get; set; }
    [ObservableProperty]
    public partial bool EnableLightsyncTakeover { get; set; } = true;
    [ObservableProperty]
    public partial bool EnableIcueTakeover { get; set; } = true;

    [JsonProperty("global_brightness")]
    [ObservableProperty]
    public partial float GlobalBrightness { get; set; } = 1.0f;

    [JsonProperty("keyboard_brightness_modifier")]
    [ObservableProperty]
    public partial float KeyboardBrightness { get; set; } = 1.0f;

    [JsonProperty("peripheral_brightness_modifier")]
    [ObservableProperty]
    public partial float PeripheralBrightness { get; set; } = 1.0f;

    [ObservableProperty]
    public partial bool GetDevReleases { get; set; }
    [ObservableProperty]
    public partial bool GetPointerUpdates { get; set; } = true;
    [ObservableProperty]
    public partial AuroraProcessPriority ProcessPriority { get; set; } = AuroraProcessPriority.EfficiencyMode;
    [ObservableProperty]
    public partial CpuAffinityMode CpuAffinityMode { get; set; } = CpuAffinityMode.Automatic;
    // Persist group:logical-processor addresses; Windows CPU Set IDs can change after a restart.
    [ObservableProperty]
    public partial List<string> ManualCpuAffinity { get; set; } = [];
    [ObservableProperty]
    public partial BitmapAccuracy BitmapAccuracy { get; set; } = BitmapAccuracy.Good;
    [ObservableProperty]
    public partial bool EnableAudioCapture2 { get; set; } = true;
    [ObservableProperty]
    public partial bool EnableAudioEnumeration { get; set; } = true;
    [ObservableProperty]
    public partial bool EnableMediaInfo { get; set; } = true;
    [ObservableProperty]
    public partial bool EnableInputCapture { get; set; } = true;
    [ObservableProperty]
    public partial bool EnableHttpListener { get; set; } = true;
    [ObservableProperty]
    public partial List<string> HttpListenInterfaceNames { get; set; } = [];
    [ObservableProperty]
    public partial bool EnableIpcListener { get; set; } = true;
    [ObservableProperty]
    public partial bool EnableHardwareInfo { get; set; } = true;
    [ObservableProperty]
    public partial bool EnableWinRing0Monitor { get; set; }
    [ObservableProperty]
    public partial bool EnableShutdownOnConflict { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Fps))]
    public partial int UpdateDelay { get; set; } = 30;

    public double Fps => 1000d / UpdateDelay;

    [JsonProperty("updates_check_on_start_up")]
    [ObservableProperty]
    public partial bool UpdatesCheckOnStartUp { get; set; } = true;

    [ObservableProperty]
    public partial bool UpdateBackground { get; set; } = true;

    [JsonProperty("start_silently")]
    [ObservableProperty]
    public partial bool StartSilently { get; set; }

    [JsonProperty("close_mode")]
    [ObservableProperty]
    public partial AppExitMode CloseMode { get; set; } = AppExitMode.Minimize;

    [JsonProperty("mouse_orientation")]
    [ObservableProperty]
    public partial MouseOrientationType MouseOrientation { get; set; } = MouseOrientationType.RightHanded;

    [JsonProperty("keyboard_brand")]
    [ObservableProperty]
    public partial PreferredKeyboard KeyboardBrand { get; set; } = PreferredKeyboard.None;

    [JsonProperty("keyboard_localization")]
    [ObservableProperty]
    public partial PreferredKeyboardLocalization KeyboardLocalization { get; set; } = PreferredKeyboardLocalization.None;

    [JsonProperty("mouse_preference")]
    [ObservableProperty]
    public partial PreferredMouse MousePreference { get; set; } = PreferredMouse.Generic_Peripheral;

    [JsonProperty("mousepad_preference")]
    [ObservableProperty]
    public partial PreferredMousepad MousepadPreference { get; set; } = PreferredMousepad.None;

    [ObservableProperty]
    public partial PreferredHeadset HeadsetPreference { get; set; } = PreferredHeadset.None;
    [ObservableProperty]
    public partial PreferredChromaLeds ChromaLedsPreference { get; set; } = PreferredChromaLeds.Automatic;

    [JsonProperty("virtualkeyboard_keycap_type")]
    [ObservableProperty]
    public partial KeycapType VirtualkeyboardKeycapType { get; set; } = KeycapType.Default;

    [JsonProperty("detection_mode")]
    [ObservableProperty]
    public partial ApplicationDetectionMode DetectionMode { get; set; } = ApplicationDetectionMode.WindowsEvents;

    [ObservableProperty]
    public partial bool OverlaysInPreview { get; set; } = true;

    [ObservableProperty]
    public partial ObservableCollection<string> ExcludedPrograms { get; set; } = [];

    public List<BitmapAccuracy> BitmapAccuracies { get; } =
    [
        BitmapAccuracy.Best,
        BitmapAccuracy.Good,
        BitmapAccuracy.Lowest
    ];

    //Blackout and Night theme
    [JsonProperty("time_based_dimming_enabled")]
    [ObservableProperty]
    public partial bool TimeBasedDimmingEnabled { get; set; }

    [JsonProperty("time_based_dimming_affect_games")]
    [ObservableProperty]
    public partial bool TimeBasedDimmingAffectGames { get; set; }

    [JsonProperty("time_based_dimming_start_hour")]
    [ObservableProperty]
    public partial int TimeBasedDimmingStartHour { get; set; } = 21;

    [JsonProperty("time_based_dimming_start_minute")]
    [ObservableProperty]
    public partial int TimeBasedDimmingStartMinute { get; set; }

    [JsonProperty("time_based_dimming_end_hour")]
    [ObservableProperty]
    public partial int TimeBasedDimmingEndHour { get; set; } = 8;

    [JsonProperty("time_based_dimming_end_minute")]
    [ObservableProperty]
    public partial int TimeBasedDimmingEndMinute { get; set; }

    [JsonProperty("nighttime_enabled")]
    [ObservableProperty]
    public partial bool NighttimeEnabled { get; set; }

    [JsonProperty("nighttime_start_hour")]
    [ObservableProperty]
    public partial int NighttimeStartHour { get; set; } = 20;

    [JsonProperty("nighttime_start_minute")]
    [ObservableProperty]
    public partial int NighttimeStartMinute { get; set; }

    [JsonProperty("nighttime_end_hour")]
    [ObservableProperty]
    public partial int NighttimeEndHour { get; set; } = 7;

    [JsonProperty("nighttime_end_minute")]
    [ObservableProperty]
    public partial int NighttimeEndMinute { get; set; }

    // Idle Effects
    [JsonProperty("idle_type")]
    [ObservableProperty]
    public partial IdleEffects IdleType { get; set; } = IdleEffects.None;

    [JsonProperty("idle_delay")]
    [ObservableProperty]
    public partial int IdleDelay { get; set; } = 5;

    [JsonProperty("idle_speed")]
    [ObservableProperty]
    public partial float IdleSpeed { get; set; } = 1.0f;

    [JsonProperty("idle_effect_primary_color")]
    [ObservableProperty]
    public partial Color IdleEffectPrimaryColor { get; set; } = Color.Lime;

    [JsonProperty("idle_effect_secondary_color")]
    [ObservableProperty]
    public partial Color IdleEffectSecondaryColor { get; set; } = Color.Black;

    [JsonProperty("idle_amount")]
    [ObservableProperty]
    public partial int IdleAmount { get; set; } = 5;

    [JsonProperty("idle_frequency")]
    [ObservableProperty]
    public partial float IdleFrequency { get; set; } = 2.5f;

    [ObservableProperty]
    public partial string ObsWebsocketUrl { get; set; } = "ws://localhost:4455";

    //Hardware Monitor
    [ObservableProperty]
    public partial int HardwareMonitorUpdateRate { get; set; } = 500;
    [ObservableProperty]
    public partial int HardwareMonitorMaxQueue { get; set; } = 8;
    [ObservableProperty]
    public partial bool HardwareMonitorUseAverageValues { get; set; } = true;

    [ObservableProperty]
    public partial double Width { get; set; } = 1200;
    [ObservableProperty]
    public partial double Height { get; set; } = 800;
    [ObservableProperty]
    public partial double Top { get; set; } = 50;
    [ObservableProperty]
    public partial double Left { get; set; } = 50;
    [ObservableProperty]
    public partial SavedWindowState WindowState { get; set; } = SavedWindowState.Normal;

    //BitmapDebug Data
    [ObservableProperty]
    public partial bool BitmapDebugTopMost { get; set; }
    [ObservableProperty]
    public partial bool BitmapWindowOnStartUp { get; set; }

    //httpDebug Data
    [ObservableProperty]
    public partial bool HttpDebugTopMost { get; set; }
    [ObservableProperty]
    public partial bool HttpWindowOnStartUp { get; set; }

    [ObservableProperty]
    public partial LogEventLevel LogLevel { get; set; } = LogEventLevel.Information;

    [ObservableProperty]
    public partial ObservableConcurrentDictionary<string, IEvaluatable> EvaluatableTemplates { get; set; } = new();

    [ObservableProperty]
    public partial List<string> ProfileOrder { get; set; } = [
        "discord", "chroma", "logitech"
    ];

    [JsonProperty("GSIAudioRenderDevice", NullValueHandling = NullValueHandling.Ignore)]
    [ObservableProperty]
    public partial string GsiAudioRenderDevice { get; set; } = AudioDevices.DefaultDeviceId;

    [JsonProperty("GSIAudioCaptureDevice", NullValueHandling = NullValueHandling.Ignore)]
    [ObservableProperty]
    public partial string GsiAudioCaptureDevice { get; set; } = AudioDevices.DefaultDeviceId;

    [ObservableProperty]
    public partial string GsiNetworkDevice { get; set; } = "Local Area Connection";

    [ObservableProperty]
    public partial IList<string> Migrations { get; set; } = [];

    [ObservableProperty]
    public partial bool? AutoInstallGsi { get; set; }

    /// <summary>
    /// Called after the configuration file has been deserialized or created for the first time.
    /// </summary>
    public void OnPostLoad()
    {
        // Setup events that will trigger PropertyChanged when child collections change (to trigger a save)
        ExcludedPrograms.CollectionChanged += (_, _) =>
            OnPropertyChanged(nameof(ExcludedPrograms));
        EvaluatableTemplates.CollectionChanged += (_, _) =>
            OnPropertyChanged(nameof(EvaluatableTemplates));
    }
}

public static class ExtensionHelpers
{
    public static bool IsAutomaticGeneration(this PreferredKeyboardLocalization self)
    {
        return self is PreferredKeyboardLocalization.ansi or PreferredKeyboardLocalization.iso;
    }
}
