using System.Drawing;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles.Dota_2.GSI;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Settings.Layers.Editor;
using AuroraRgb.Utils;
using Newtonsoft.Json;

namespace AuroraRgb.Profiles.Dota_2.Layers;

public partial class Dota2KillstreakLayerHandlerProperties : LayerHandlerProperties2Color
{
    private Color? _noKillstreakColor;

    [JsonProperty("_NoKillstreakColor")]
    public Color NoKillstreakColor => Logic?._NoKillstreakColor ?? _noKillstreakColor ?? Color.Empty;

    private Color? _firstKillstreakColor;

    [JsonProperty("_FirstKillstreakColor")]
    public Color FirstKillstreakColor => Logic?._FirstKillstreakColor ?? _firstKillstreakColor ?? Color.Empty;


    [JsonProperty("_DoubleKillstreakColor")]
    [LayerProperty]
    public partial Color DoubleKillstreakColor { get; set; }


    [JsonProperty("_TripleKillstreakColor")]
    [LayerProperty]
    public partial Color TripleKillstreakColor { get; set; }

    [JsonProperty("_QuadKillstreakColor")]
    [LayerProperty]
    public partial Color QuadKillstreakColor { get; set; }

    [JsonProperty("_PentaKillstreakColor")]
    [LayerProperty]
    public partial Color PentaKillstreakColor { get; set; }

    [JsonProperty("_HexaKillstreakColor")]
    [LayerProperty]
    public partial Color HexaKillstreakColor { get; set; }

    [JsonProperty("_SeptaKillstreakColor")]
    [LayerProperty]
    public partial Color SeptaKillstreakColor { get; set; }

    [JsonProperty("_OctaKillstreakColor")]
    [LayerProperty]
    public partial Color OctaKillstreakColor { get; set; }


    [JsonProperty("_NonaKillstreakColor")]
    [LayerProperty]
    public partial Color NonaKillstreakColor { get; set; }


    [JsonProperty("_DecaKillstreakColor")]
    [LayerProperty]
    public partial Color DecaKillstreakColor { get; set; }

    public override void Default()
    {
        base.Default();

        _noKillstreakColor = Color.FromArgb(0, 0, 0, 0); //No Streak
        _firstKillstreakColor = Color.FromArgb(0, 0, 0, 0); //First kill
        _doubleKillstreakColor = Color.FromArgb(255, 255, 255); //Double Kill
        _tripleKillstreakColor = Color.FromArgb(0, 255, 0); //Killing Spree
        _quadKillstreakColor = Color.FromArgb(128, 0, 255); //Dominating
        _pentaKillstreakColor = Color.FromArgb(255, 100, 100); //Mega Kill
        _hexaKillstreakColor = Color.FromArgb(255, 80, 0); //Unstoppable
        _septaKillstreakColor = Color.FromArgb(130, 180, 130); //Wicked Sick
        _octaKillstreakColor = Color.FromArgb(255, 0, 255); //Monster Kill
        _nonaKillstreakColor = Color.FromArgb(255, 0, 0); //Godlike
        _decaKillstreakColor = Color.FromArgb(255, 80, 0); //Godlike+
    }

}

public class Dota2KillstreakLayerHandler() : LayerHandler<Dota2KillstreakLayerHandlerProperties>("Dota 2 - Killstreak"), ILayerEditorSource
{
    private const long KsDuration = 4000;

    private bool _isPlayingKillStreakAnimation;
    private double _ksBlendAmount;
    private long _ksEndTime;
    private int _currentKillCount;

    private static readonly LayerEditorDefinition Definition = new(
        new LayerEditorColumn(
            LayerEditorField.For("Double Kill Color", (Dota2KillstreakLayerHandlerProperties properties) => properties.DoubleKillstreakColor),
            LayerEditorField.For("Killing Spree Color", (Dota2KillstreakLayerHandlerProperties properties) => properties.TripleKillstreakColor),
            LayerEditorField.For("Dominating Color", (Dota2KillstreakLayerHandlerProperties properties) => properties.QuadKillstreakColor),
            LayerEditorField.For("Mega Kill Color", (Dota2KillstreakLayerHandlerProperties properties) => properties.PentaKillstreakColor),
            LayerEditorField.For("Unstoppable Color", (Dota2KillstreakLayerHandlerProperties properties) => properties.HexaKillstreakColor)),
        new LayerEditorColumn(
            LayerEditorField.For("Wicked Sick Color", (Dota2KillstreakLayerHandlerProperties properties) => properties.SeptaKillstreakColor),
            LayerEditorField.For("Monster Kill Color", (Dota2KillstreakLayerHandlerProperties properties) => properties.OctaKillstreakColor),
            LayerEditorField.For("Godlike Color", (Dota2KillstreakLayerHandlerProperties properties) => properties.NonaKillstreakColor),
            LayerEditorField.For("Godlike+ Color", (Dota2KillstreakLayerHandlerProperties properties) => properties.DecaKillstreakColor)));

    public LayerEditorDefinition GetEditorDefinition() => Definition;

    private bool _empty = true;
    public override EffectLayer Render(IGameState gameState)
    {
        if (_isPlayingKillStreakAnimation && Time.GetMillisecondsSinceEpoch() >= _ksEndTime)
        {
            _isPlayingKillStreakAnimation = false;
        }

        if (gameState is not GameStateDota2 dota2State) return EmptyLayer.Instance;
        if(_currentKillCount < dota2State.Player.Kills)
        {    //player got a kill
            _isPlayingKillStreakAnimation = true;

            _ksEndTime = Time.GetMillisecondsSinceEpoch() + KsDuration;
        }
        _currentKillCount = dota2State.Player.Kills;
                
        var ksEffectValue = GetKsEffectValue();
        if (ksEffectValue <= 0 && !_empty)
        {
            return EmptyLayer.Instance;
        }

        if (dota2State.Player.KillStreak < 2) return EmptyLayer.Instance;
        var ksColor = GetKillStreakColor(dota2State.Player.KillStreak);

        if (!(ksEffectValue > 0)) return EmptyLayer.Instance;
        EffectLayer.Clear();
        var color = ColorUtils.BlendColors(Color.Transparent, ksColor, ksEffectValue);
        EffectLayer.Fill(in color);
        _empty = false;

        return EffectLayer;
    }

    private Color GetKillStreakColor(int killstreakCount)
    {
        return killstreakCount switch
        {
            0 => Properties.NoKillstreakColor,
            1 => Properties.FirstKillstreakColor,
            2 => Properties.DoubleKillstreakColor,
            3 => Properties.TripleKillstreakColor,
            4 => Properties.QuadKillstreakColor,
            5 => Properties.PentaKillstreakColor,
            6 => Properties.HexaKillstreakColor,
            7 => Properties.SeptaKillstreakColor,
            8 => Properties.OctaKillstreakColor,
            9 => Properties.NonaKillstreakColor,
            >= 10 => Properties.DecaKillstreakColor,
            _ => Color.Transparent
        };
    }

    private double GetKsEffectValue()
    {
        if (_isPlayingKillStreakAnimation)
        {
            _ksBlendAmount += 0.15;
            return _ksBlendAmount = (_ksBlendAmount > 1.0 ? 1.0 : _ksBlendAmount);
        }

        _ksBlendAmount -= 0.15;
        return _ksBlendAmount = (_ksBlendAmount < 0.0 ? 0.0 : _ksBlendAmount);
    }
}
