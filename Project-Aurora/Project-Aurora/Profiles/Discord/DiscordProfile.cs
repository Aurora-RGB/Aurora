using System.Drawing;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles.Discord.Layers;
using AuroraRgb.Settings;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Settings.Overrides.Logic;
using Common.Devices;

namespace AuroraRgb.Profiles.Discord;

public class DiscordProfile : ApplicationProfile
{
    public override void Reset()
    {
        base.Reset();

        //makes the color red when mic is muted
        var overrideLookupTableBuilder = new OverrideLookupTableBuilder<Color>();
        overrideLookupTableBuilder.AddEntry(Color.Red, new BooleanGSIBoolean("User/SelfMute"));

        OverlayLayers =
        [
            new("Mic Status", new SolidColorLayerHandler
            {
                Properties = new LayerHandlerProperties
                {
                    StoredPrimaryColor = Color.Lime,
                    StoredSequence = new KeySequence([DeviceKeys.PAUSE_BREAK])
                }
            }, new OverrideLogicBuilder()
                .SetDynamicBoolean(nameof(LayerHandlerProperties.StoredEnabled), new StringComparison(
                        new StringGSIString { VariablePath = new VariablePath("Voice/Name") },
                        "",
                        StringComparisonOperator.NotEqual
                    )
                ).SetLookupTable(nameof(LayerHandlerProperties.StoredPrimaryColor), overrideLookupTableBuilder)),

            new("Mentions", new SolidColorLayerHandler
            {
                Properties = new LayerHandlerProperties
                {
                    StoredPrimaryColor = Color.Yellow,
                    StoredSequence = new KeySequence([DeviceKeys.PRINT_SCREEN])
                }
            }, new OverrideLogicBuilder().SetDynamicBoolean(nameof(LayerHandlerProperties.StoredEnabled), new BooleanGSIBoolean("User/Mentions"))),

            new("Unread Messages", new SolidColorLayerHandler
            {
                Properties = new LayerHandlerProperties
                {
                    StoredPrimaryColor = Color.LightBlue,
                    StoredSequence = new KeySequence([DeviceKeys.PRINT_SCREEN, DeviceKeys.SCROLL_LOCK, DeviceKeys.PAUSE_BREAK])
                }
            }, new OverrideLogicBuilder().SetDynamicBoolean(nameof(LayerHandlerProperties.StoredEnabled), new BooleanGSIBoolean("User/UnreadMessages"))),

            new ("Voice Activity", new DiscordVoiceActivityLayerHandler
            {
                Properties = new DiscordVoiceActivityLayerHandlerProperties
                {
                    StoredSequence = new KeySequence([
                        DeviceKeys.INSERT, DeviceKeys.HOME, DeviceKeys.PAGE_UP, DeviceKeys.DELETE, DeviceKeys.END, DeviceKeys.PAGE_DOWN
                    ])
                }
            }),
        ];
    }
}