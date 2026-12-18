using System;
using System.Windows;
using AuroraRgb.Profiles.Dota_2.Layers;
using AuroraRgb.Profiles.LeagueOfLegends.Layers;

namespace AuroraRgb.Settings.Layers.Controls;

internal static class LayerEditorSections
{
    public static FrameworkElement Create(ILayerHandler handler, string id) => (id, handler) switch
    {
        ("AmbilightCaptureTarget", AmbilightLayerHandler layer) => new Control_AmbilightLayer(layer),
        ("AnimationTrigger", AnimationLayerHandler layer) => new Control_AnimationLayer(layer),
        ("EqualizerAudio", EqualizerLayerHandler layer) => new ControlEqualizerLayer(layer),
        ("ScriptSettings", ScriptLayerHandler layer) => new Control_ScriptLayer(layer),
        ("ShortcutList", ShortcutAssistantLayerHandler layer) => new ControlShortcutAssistantLayer(layer),
        ("ParticlePreview", SimpleParticleLayerHandler layer) => new Control_ParticleLayer(layer),
        ("WrapperKeyCloning", WrapperLightsLayerHandler layer) => new Control_WrapperLightsLayer(layer),
        ("ChampionColors", LoLBackgroundLayerHandler layer) => new LoLBackgroundLayer(layer),
        ("HeroAbilityAnimation", Dota2HeroAbilityEffectsLayerHandler layer) => new Control_Dota2HeroAbilityEffectsLayer(layer),
        _ => throw new ArgumentException($"No WPF editor is registered for '{id}' on {handler.GetType().Name}.", nameof(id))
    };
}
