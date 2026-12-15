using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using AuroraRgb.Profiles.Desktop;
using AuroraRgb.Profiles.Generic;
using AuroraRgb.Settings;
using AuroraRgb.Settings.Layers;

namespace AuroraRgb.Profiles;

public class LightEventConfig : INotifyPropertyChanged
{
    public string[] ProcessNames
    {
        get;
        set
        {
            field = value.Select(s => s.ToLower()).ToArray();
            ProcessNamesChanged?.Invoke(this, EventArgs.Empty);
        }
    } = [];

    public event EventHandler<EventArgs>? ProcessNamesChanged;

    /// <summary>One or more REGULAR EXPRESSIONS that can be used to match the title of an application</summary>
    public Regex[]? ProcessTitles { get; init; }

    public string Name { get; init; } = "Unset";

    public string ID { get; init; } = DateTime.Now.ToString(CultureInfo.InvariantCulture);

    public string AppID { get; init; } = string.Empty;

    public Type SettingsType { get; }
    public Type ProfileType { get; }
    public Type GameStateType { get; }

    internal Func<Application, LightEvent> CreateLightEvent { get; }
    internal Func<ApplicationProfile> CreateProfile { get; }
    internal Func<Application, UserControl> CreateOverviewControl { get; }
    internal Func<IGameState> CreateGameState { get; }
    internal Func<string, NewtonsoftGameState>? CreateJsonGameState { get; }
    internal Func<ApplicationSettings> CreateSettings { get; }

    public string IconURI { get; init; } = "UNSET ICON";

    public HashSet<Type> ExtraAvailableLayers { get; } = [];

    public bool EnableByDefault { get; init; } = true;
    public bool EnableOverlaysByDefault { get; set; } = true;
    public int Priority { get; init; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public LightEventConfig(Factories factories)
    {
        ProfileType = factories.ProfileType;
        CreateProfile = factories.Profile;
        CreateOverviewControl = factories.OverviewControl;
        CreateLightEvent = factories.LightEvent ?? (static application => new GameEvent_Generic(application));
        GameStateType = factories.GameState?.Type ?? typeof(DesktopState);
        CreateGameState = factories.GameState?.Create ?? (static () => new DesktopState());
        CreateJsonGameState = factories.GameState?.FromJson;
        SettingsType = factories.Settings?.Type ?? typeof(ApplicationSettings);
        CreateSettings = factories.Settings?.Create ?? (static () => new ApplicationSettings());
    }

    public sealed record Factories(Type ProfileType, Func<ApplicationProfile> Profile,
        Func<Application, UserControl> OverviewControl, Func<Application, LightEvent>? LightEvent = null,
        (Type Type, Func<IGameState> Create, Func<string, NewtonsoftGameState>? FromJson)? GameState = null,
        (Type Type, Func<ApplicationSettings> Create)? Settings = null);

    public LightEventConfig WithLayer<T>() where T : ILayerHandler {
        ExtraAvailableLayers.Add(typeof(T));
        return this;
    }
}