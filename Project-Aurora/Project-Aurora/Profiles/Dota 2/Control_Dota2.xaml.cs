using System;
using System.IO;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using AuroraRgb.Profiles.Dota_2.GSI;
using AuroraRgb.Profiles.Dota_2.GSI.Nodes;
using AuroraRgb.Utils.Steam;

namespace AuroraRgb.Profiles.Dota_2;

/// <summary>
/// Interaction logic for Control_Dota2.xaml
/// </summary>
public partial class Control_Dota2
{
    private readonly Dota2 _profileManager;

    private int _respawnTime = 15;
    private readonly Timer _previewRespawnTimer;
    private int _killstreak;

    public Control_Dota2(Application profile)
    {
        _profileManager = (Dota2)profile;
        InitializeComponent();

        SetSettings();

        _previewRespawnTimer = new Timer(1000);
        _previewRespawnTimer.Elapsed += preview_respawn_timer_Tick;

        _profileManager.ProfileChanged += Control_Dota2_ProfileChanged;
    }

    private void Control_Dota2_ProfileChanged(object? sender, EventArgs e)
    {
        SetSettings();
    }

    private void SetSettings()
    {
        if (preview_team.HasItems) return;
        preview_team.Items.Add(DotaPlayerTeam.None);
        preview_team.Items.Add(DotaPlayerTeam.Dire);
        preview_team.Items.Add(DotaPlayerTeam.Radiant);
    }

    private void preview_respawn_timer_Tick(object? sender, EventArgs e)
    {
        Dispatcher.Invoke(
            () =>
            {
                if (_profileManager.Config.Event.GameState is not GameStateDota2 state)
                {
                    _previewRespawnTimer.Stop();
                    preview_killplayer.IsEnabled = true;
                    return;
                }

                if (_respawnTime < 0)
                {
                    state.Hero.IsAlive = true;

                    preview_killplayer.IsEnabled = true;

                    _previewRespawnTimer.Stop();
                }
                else
                {
                    preview_respawn_time.Content = "Seconds to respawn: " + _respawnTime;
                    state.Hero.SecondsToRespawn = _respawnTime;

                    _respawnTime--;
                }
            });
    }

    //Overview

    private async void patch_button_Click(object? sender, RoutedEventArgs e)
    {
        var result = await _profileManager.InstallGsi();
        if (result)
            MessageBox.Show("Aurora GSI Config file installed successfully.");
        else
            MessageBox.Show("Aurora GSI Config file could not be installed.\r\nGame is not installed.");
    }

    private void unpatch_button_Click(object? sender, RoutedEventArgs e)
    {
        if (UninstallGsi())
            MessageBox.Show("Aurora GSI Config file uninstalled successfully.");
        else
            MessageBox.Show("Aurora GSI Config file could not be uninstalled.\r\nGame is not installed.");
    }

    ////Preview

    private void preview_team_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_profileManager.Config.Event.GameState is not GameStateDota2 state) return;
        if (sender is not ComboBox { SelectedItem: DotaPlayerTeam team }) return;
        state.Player.Team = team;
    }

    private void preview_health_slider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_profileManager.Config.Event.GameState is not GameStateDota2 state) return;
        var hpVal = (int)e.NewValue;
        if (preview_health_amount is not Label) return;
        preview_health_amount.Content = hpVal + "%";
                
        state.Hero.Health = hpVal;
        state.Hero.MaxHealth = 100;
        state.Hero.HealthPercent = hpVal;
    }

    private void preview_mana_slider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_profileManager.Config.Event.GameState is not GameStateDota2 state) return;
        var mana_val = (int)e.NewValue;
        if (preview_mana_amount is not Label) return;
        preview_mana_amount.Content = mana_val + "%";

        state.Hero.Mana = mana_val;
        state.Hero.MaxMana = 100;
        state.Hero.ManaPercent = mana_val;
    }

    private void preview_killplayer_Click(object? sender, RoutedEventArgs e)
    {
        if (_profileManager.Config.Event.GameState is not GameStateDota2 state) return;
        state.Hero.IsAlive = false;

        _respawnTime = 15;
        state.Hero.SecondsToRespawn = _respawnTime;
        preview_killplayer.IsEnabled = false;
        state.Player.KillStreak = _killstreak = 0;
        preview_killstreak_label.Content = "Killstreak: " + _killstreak;

        _previewRespawnTimer.Start();
    }

    private void preview_addkill_Click(object? sender, RoutedEventArgs e)
    {
        if (_profileManager.Config.Event.GameState is not GameStateDota2 state) return;
        state.Player.KillStreak = _killstreak++;
        state.Player.Kills++;
        preview_killstreak_label.Content = "Killstreak: " + _killstreak;
    }

    private bool UninstallGsi()
    {
        var installPath = SteamUtils.GetGamePath(570);
        if (string.IsNullOrWhiteSpace(installPath)) return false;
        var path = Path.Combine(installPath, "game", "dota", "cfg", "gamestate_integration", "gamestate_integration_aurora.cfg");

        if (File.Exists(path))
            File.Delete(path);

        return true;

    }
}