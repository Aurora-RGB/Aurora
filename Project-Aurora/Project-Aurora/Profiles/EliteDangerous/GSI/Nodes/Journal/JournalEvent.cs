using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AuroraRgb.Profiles.EliteDangerous.GSI.Nodes.Journal;

public enum EventType
{
    FSDTarget,
    StartJump,
    SupercruiseEntry,
    SupercruiseExit,
    Fileheader,
    FSDJump,
    Loadout,
    Music,
    LaunchFighter,
    DockFighter,
    FighterDestroyed,
    FighterRebuilt,
}

public class JournalEvent
{
    public DateTime timestamp;
    public EventType @event;
}

public class JournalEventJsonConverter : JsonConverter
{
    public override bool CanConvert(Type objectType)
    {
        return typeof(JournalEvent).IsAssignableFrom(objectType);
    }

    public override object? ReadJson(JsonReader reader,
        Type objectType, object? existingValue, JsonSerializer serializer)
    {
        var item = JObject.Load(reader);

        return item.Value<string>("event") switch
        {
            "FSDTarget" => item.ToObject<Events.FSDTarget>(),
            "StartJump" => item.ToObject<Events.StartJump>(),
            "SupercruiseEntry" => item.ToObject<Events.SupercruiseEntry>(),
            "SupercruiseExit" => item.ToObject<Events.SupercruiseExit>(),
            "Fileheader" => item.ToObject<Events.Fileheader>(),
            "FSDJump" => item.ToObject<Events.FSDJump>(),
            "Loadout" => item.ToObject<Events.Loadout>(),
            "Music" => item.ToObject<Events.Music>(),
            "LaunchFighter" => item.ToObject<Events.LaunchFighter>(),
            "DockFighter" => item.ToObject<Events.DockFighter>(),
            "FighterDestroyed" => item.ToObject<Events.FighterDestroyed>(),
            "FighterRebuilt" => item.ToObject<Events.FighterRebuilt>(),
            _ => null
        };
    }

    public override void WriteJson(JsonWriter writer,
        object? value, JsonSerializer serializer)
    {
        throw new NotImplementedException();
    }
}