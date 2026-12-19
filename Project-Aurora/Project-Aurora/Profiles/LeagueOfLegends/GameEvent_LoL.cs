using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AuroraRgb.Modules;
using AuroraRgb.Profiles.LeagueOfLegends.GSI;
using AuroraRgb.Profiles.LeagueOfLegends.GSI.Nodes;
using AuroraRgb.Utils;
using Common.Utils;
using Newtonsoft.Json;

namespace AuroraRgb.Profiles.LeagueOfLegends;

public sealed class GameEventLoL : LightEvent
{
    private static readonly Uri Uri = new("https://127.0.0.1:2999/liveclientdata/allgamedata");

    private readonly HttpClient _client;
    private readonly SingleConcurrentThread _updateThread;

    private _RootGameData? _allGameData;
    private bool _updatedOnce;
    private CancellationTokenSource _cancellationTokenSource = new();

    public GameEventLoL(Application application) : base(application)
    {
        //ignore ssl errors
        var handler = new HttpClientHandler();
        handler.ServerCertificateCustomValidationCallback = (_, _, _, _) => true;
        _client = new HttpClient(handler);
        _updateThread = new SingleConcurrentThread("LoL update thread", UpdateData, ExceptionCallback);
    }

    private void ExceptionCallback(object? arg1, SingleThreadExceptionEventArgs arg2)
    {
        Global.logger.Error(arg2.Exception, "Error updating LoL data");
        _updateThread.Trigger();
    }

    public override void OnStart()
    {
        var cancelSource = _cancellationTokenSource;
        _cancellationTokenSource = new CancellationTokenSource();
        cancelSource.Dispose();
        _updateThread.Trigger();
    }

    public override void OnStop()
    {
        var cancelSource = _cancellationTokenSource;
        cancelSource.Cancel();
    }

    public override void UpdateTick()
    {
        if (!_updatedOnce)
            return;

        var data = _allGameData;
        if (data is not { gameData: { } match, activePlayer: { championStats: not null } ap })
        {
            GameState = new GameState_LoL();
            return;
        }

        if (GameState is not GameState_LoL s) return;

        try
        {
            #region Match

            s.Match.InGame = true;
            s.Match.GameMode = match.gameMode ?? string.Empty;
            s.Match.GameTime = match.gameTime;

            #endregion

            #region Player

            s.Player.Level = ap.level;
            s.Player.Gold = ap.currentGold;
            s.Player.SummonerName = ap.summonerName ?? string.Empty;

            #region Abilities

            s.Player.Abilities.Q.Level = ap.abilities?.Q?.abilityLevel ?? 0;
            s.Player.Abilities.Q.Name = ap.abilities?.Q?.displayName ?? string.Empty;
            s.Player.Abilities.W.Level = ap.abilities?.W?.abilityLevel ?? 0;
            s.Player.Abilities.W.Name = ap.abilities?.W?.displayName ?? string.Empty;
            s.Player.Abilities.E.Level = ap.abilities?.E?.abilityLevel ?? 0;
            s.Player.Abilities.E.Name = ap.abilities?.E?.displayName ?? string.Empty;
            s.Player.Abilities.R.Level = ap.abilities?.R?.abilityLevel ?? 0;
            s.Player.Abilities.R.Name = ap.abilities?.R?.displayName ?? string.Empty;

            #endregion

            #region Stats

            var stats = ap.championStats;

            s.Player.ChampionStats.AbilityPower = stats.abilityPower;
            s.Player.ChampionStats.Armor = stats.armor;
            s.Player.ChampionStats.ArmorPenetrationFlat = stats.armorPenetrationFlat;
            s.Player.ChampionStats.ArmorPenetrationPercent = stats.armorPenetrationPercent;
            s.Player.ChampionStats.AttackDamage = stats.attackDamage;
            s.Player.ChampionStats.AttackRange = stats.attackRange;
            s.Player.ChampionStats.AttackSpeed = stats.attackSpeed;
            s.Player.ChampionStats.BonusArmorPenetrationPercent = stats.bonusArmorPenetrationPercent;
            s.Player.ChampionStats.BonusMagicPenetrationPercent = stats.bonusMagicPenetrationPercent;
            s.Player.ChampionStats.CooldownReduction = stats.cooldownReduction;
            s.Player.ChampionStats.CritChance = stats.critChance;
            s.Player.ChampionStats.CritDamagePercent = stats.critDamage;
            s.Player.ChampionStats.HealthCurrent = stats.currentHealth;
            s.Player.ChampionStats.HealthRegenRate = stats.healthRegenRate;
            s.Player.ChampionStats.LifeSteal = stats.lifeSteal;
            s.Player.ChampionStats.MagicLethality = stats.magicLethality;
            s.Player.ChampionStats.MagicPenetrationFlat = stats.magicPenetrationFlat;
            s.Player.ChampionStats.MagicPenetrationPercent = stats.magicPenetrationPercent;
            s.Player.ChampionStats.MagicResist = stats.magicResist;
            s.Player.ChampionStats.HealthMax = stats.maxHealth;
            s.Player.ChampionStats.MoveSpeed = stats.moveSpeed;
            s.Player.ChampionStats.PhysicalLethality = stats.physicalLethality;
            s.Player.ChampionStats.ResourceMax = stats.resourceMax;
            s.Player.ChampionStats.ResourceRegenRate = stats.resourceRegenRate;
            s.Player.ChampionStats.ResourceType = EnumUtils.ParseGenerated<ResourceType>(stats.resourceType, ResourceTypeFactory.TryParse, ignoreCase: true) ?? ResourceType.Unknown;
            s.Player.ChampionStats.ResourceCurrent = stats.resourceValue;
            s.Player.ChampionStats.SpellVamp = stats.spellVamp;
            s.Player.ChampionStats.Tenacity = stats.tenacity;

            #endregion

            #region Runes

            //TODO

            #endregion

            #region allPlayer data

            //there's some data in allPlayers about the user that is not contained in activePlayer...
            var p = data.allPlayers?.FirstOrDefault(player => player?.summonerName is { } name && name == ap.summonerName);
            if (p == null)
                return;
            //if we can't find it, skip

            s.Player.Champion = EnumUtils.ParseGenerated<Champion>(
                p.championName?.Replace(" ", "").Replace("'", "").Replace(".", ""), ChampionFactory.TryParse, ignoreCase: true) ?? Champion.Unknown;
            s.Player.SpellD = EnumUtils.ParseGenerated<SummonerSpell>(
                p.summonerSpells?.summonerSpellOne?.displayName?.Replace(" ", ""), SummonerSpellFactory.TryParse, ignoreCase: true) ?? SummonerSpell.Unknown;
            s.Player.SpellF = EnumUtils.ParseGenerated<SummonerSpell>(
                p.summonerSpells?.summonerSpellTwo?.displayName?.Replace(" ", ""), SummonerSpellFactory.TryParse, ignoreCase: true) ?? SummonerSpell.Unknown;
            s.Player.Team = EnumUtils.ParseGenerated<Team>(p.team, TeamFactory.TryParse, ignoreCase: true) ?? Team.Unknown;
            s.Player.Position = EnumUtils.ParseGenerated<Position>(p.position, PositionFactory.TryParse, ignoreCase: true) ?? Position.Unknown;

            s.Player.IsDead = p.isDead;
            s.Player.RespawnTimer = p.respawnTimer;
            s.Player.Kills = p.scores?.kills ?? 0;
            s.Player.Deaths = p.scores?.deaths ?? 0;
            s.Player.Assists = p.scores?.assists ?? 0;
            s.Player.CreepScore = p.scores?.creepScore ?? 0;
            s.Player.WardScore = p.scores?.wardScore ?? 0;

            #endregion

            #region Events

            var events = data.events?.Events ?? [];
            var drags = events.OfType<_DragonKillEvent>();

            s.Match.InfernalDragonsKilled = drags.Count(d => string.Equals(d.DragonType, "fire", StringComparison.OrdinalIgnoreCase));
            s.Match.EarthDragonsKilled = drags.Count(d => string.Equals(d.DragonType, "earth", StringComparison.OrdinalIgnoreCase));
            s.Match.OceanDragonsKilled = drags.Count(d => string.Equals(d.DragonType, "water", StringComparison.OrdinalIgnoreCase));
            s.Match.CloudDragonsKilled = drags.Count(d => string.Equals(d.DragonType, "air", StringComparison.OrdinalIgnoreCase));
            s.Match.ChemtechDragonsKilled = drags.Count(d => string.Equals(d.DragonType, "chemtech", StringComparison.OrdinalIgnoreCase));
            s.Match.HextechDragonsKilled = drags.Count(d => string.Equals(d.DragonType, "hextech", StringComparison.OrdinalIgnoreCase));
            s.Match.ElderDragonsKilled = drags.Count(d => string.Equals(d.DragonType, "elder", StringComparison.OrdinalIgnoreCase));

            s.Match.BaronsKilled = events.Count(ev => ev is _BaronKillEvent);
            s.Match.HeraldsKilled = events.Count(ev => ev is _HeraldKillEvent);
            s.Match.DragonsKilled = events.Count(ev => ev is _DragonKillEvent);
            s.Match.TurretsKilled = events.Count(ev => ev is _TurretKillEvent);
            s.Match.InhibsKilled = events.Count(ev => ev is _InhibKillEvent);
            s.Match.MapTerrain = EnumUtils.ParseGenerated<MapTerrain>(match.mapTerrain, MapTerrainFactory.TryParse, ignoreCase: true) ?? MapTerrain.Unknown;

            #endregion

            #region Items

            s.Player.Items.Slot1 = GetItem(p, 0);
            s.Player.Items.Slot2 = GetItem(p, 1);
            s.Player.Items.Slot3 = GetItem(p, 2);
            s.Player.Items.Slot4 = GetItem(p, 3);
            s.Player.Items.Slot5 = GetItem(p, 4);
            s.Player.Items.Slot6 = GetItem(p, 5);
            s.Player.Items.Trinket = GetItem(p, 6);

            #endregion

            #endregion
        }
        catch (Exception e)
        {
            Global.logger.Error(e, "Error updating LoL game event");
        }
    }

    /// <summary>
    /// Tries to find an item from the nth <paramref name="slot"/>. Returns the item if it finds it, or an empty item otherwise.
    /// </summary>
    /// <param name="p"></param>
    /// <param name="slot"></param>
    /// <returns></returns>
    private static SlotNode GetItem(_AllPlayer p, int slot)
    {
        var newItem = p.items?.FirstOrDefault(item => item?.slot == slot);

        return newItem == null ? new SlotNode() : new SlotNode(newItem);
    }

    private async Task UpdateData()
    {
        if (!(await ProcessesModule.RunningProcessMonitor).IsProcessRunning("league of legends.exe"))
        {
            _allGameData = null;
            return;
        }

        var jsonData = "";
        using var res = await _client.GetAsync(Uri, _cancellationTokenSource.Token);
        if (res.IsSuccessStatusCode)
            jsonData = await res.Content.ReadAsStringAsync();

        if (string.IsNullOrWhiteSpace(jsonData) || jsonData.Contains("error"))
        {
            _allGameData = null;
            _updateThread.Trigger();
            return;
        }

        _allGameData = JsonConvert.DeserializeObject<_RootGameData>(jsonData);
        _updatedOnce = true;
        _updateThread.Trigger();
    }

    public override void Dispose()
    {
        base.Dispose();

        _client.Dispose();
        _updateThread.Dispose(200);
    }
}