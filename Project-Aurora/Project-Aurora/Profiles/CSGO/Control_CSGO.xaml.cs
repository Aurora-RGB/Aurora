using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using AuroraRgb.Profiles.CSGO.GSI;
using AuroraRgb.Profiles.CSGO.GSI.Nodes;
using AuroraRgb.Utils.Steam;
using Timer = System.Timers.Timer;

namespace AuroraRgb.Profiles.CSGO;

/// <summary>
/// Interaction logic for Control_CSGO.xaml
/// </summary>
public partial class ControlCsgo
{
    private readonly CSGO _profileManager;

    private readonly Timer _previewBombTimer;
    private readonly Timer _previewBombRemoveEffectTimer;

    private int _previewKills;
    private int _previewKillshs;
    private int _killPreviewVersion;

    public ControlCsgo(Application profile)
    {
        _profileManager = (CSGO)profile;
        InitializeComponent();

        SetSettings();

        _previewBombTimer = new Timer(45000);
        _previewBombTimer.Elapsed += preview_bomb_timer_Tick;

        _previewBombRemoveEffectTimer = new Timer(5000);
        _previewBombRemoveEffectTimer.Elapsed += preview_bomb_remove_effect_timer_Tick;

        _profileManager.ProfileChanged += Profile_manager_ProfileChanged;
    }

    private void Profile_manager_ProfileChanged(object? sender, EventArgs e)
    {
        SetSettings();
    }

    private void SetSettings()
    {
        preview_team.Items.Clear();
        preview_team.Items.Add(PlayerTeam.Undefined);
        preview_team.Items.Add(PlayerTeam.CT);
        preview_team.Items.Add(PlayerTeam.T);
        preview_team.SelectedItem = PlayerTeam.Undefined;
    }

    private void preview_bomb_timer_Tick(object? sender, EventArgs e)
    {
        Dispatcher.Invoke(
            () =>
            {
                if (_profileManager.Config.Event.GameState is not GameStateCsgo gameState)
                {
                    return;
                }
                preview_bomb_defused.IsEnabled = false;
                preview_bomb_start.IsEnabled = true;

                gameState.Round.Bomb = BombState.Exploded;
                _previewBombTimer.Stop();

                _previewBombRemoveEffectTimer.Start();
            });
    }

    private void preview_bomb_remove_effect_timer_Tick(object? sender, EventArgs e)
    {
        if (_profileManager.Config.Event.GameState is GameStateCsgo gameState)
            gameState.Round.Bomb = BombState.Undefined;
        _previewBombRemoveEffectTimer.Stop();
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
        if (sender is not ComboBox { SelectedItem: PlayerTeam team })
            return;
        if (_profileManager.Config.Event.GameState is not GameStateCsgo eventGameState)
        {
            return;
        }
        eventGameState.Player.Team = team;
        eventGameState.Round.Phase = team == PlayerTeam.Undefined ? RoundPhase.Undefined : RoundPhase.Live;
    }

    private void preview_health_slider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_profileManager.Config.Event.GameState is not GameStateCsgo gameState)
        {
            return;
        }
        var hpVal = (int)preview_health_slider.Value;
        if (preview_health_amount != null)
        {
            preview_health_amount.Content = hpVal + "%";
            gameState.Player.State.Health = hpVal;
        }
    }

    private void preview_ammo_slider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_profileManager.Config.Event.GameState is not GameStateCsgo gameState)
        {
            return;
        }
        var ammoVal = (int)preview_ammo_slider.Value;
        if (preview_ammo_amount != null)
        {
            preview_ammo_amount.Content = ammoVal + "%";
            gameState.Player.Weapons.ActiveWeapon.AmmoClip = ammoVal;
            gameState.Player.Weapons.ActiveWeapon.AmmoClipMax = 100;
        }
    }

    private void preview_flash_slider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_profileManager.Config.Event.GameState is not GameStateCsgo gameState) return;

        var flashVal = (int)e.NewValue;
        if (preview_flash_amount != null)
        {
            preview_flash_amount.Content = flashVal + "%";
            gameState.Player.State.Flashed = (int)(flashVal / 100.0 * 255.0);
        }
    }

    private void preview_burning_slider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_profileManager.Config.Event.GameState is not GameStateCsgo gameState) return;

        var burningVal = (int)e.NewValue;
        if (preview_burning_amount != null)
        {
            preview_burning_amount.Content = burningVal + "%";
            gameState.Player.State.Burning = (int)(burningVal / 100.0 * 255.0);
        }
    }

    private void preview_bomb_start_Click(object? sender, RoutedEventArgs e)
    {
        if (_profileManager.Config.Event.GameState is not GameStateCsgo gameState) return;

        preview_bomb_defused.IsEnabled = true;
        preview_bomb_start.IsEnabled = false;

        gameState.Round.Bomb = BombState.Planted;
        _previewBombTimer.Start();
        _previewBombRemoveEffectTimer.Stop();
    }

    private void preview_bomb_defused_Click(object? sender, RoutedEventArgs e)
    {
        if (_profileManager.Config.Event.GameState is not GameStateCsgo gameState) return;

        preview_bomb_defused.IsEnabled = false;
        preview_bomb_start.IsEnabled = true;

        gameState.Round.Bomb = BombState.Defused;
        _previewBombTimer.Stop();
        _previewBombRemoveEffectTimer.Start();
    }

    private void preview_typing_enabled_Checked(object? sender, RoutedEventArgs e)
    {
        if (_profileManager.Config.Event.GameState is not GameStateCsgo gameState)
        {
            return;
        }
        gameState.Player.Activity = preview_typing_enabled.IsChecked.HasValue &&
                                    preview_typing_enabled.IsChecked.Value ? PlayerActivity.TextInput : PlayerActivity.Undefined;
    }

    private async void preview_respawn_Click(object? sender, RoutedEventArgs e)
    {
        if (_profileManager.Config.Event.GameState is not GameStateCsgo gameState)
        {
            return;
        }
        gameState.Provider.SteamID = gameState.Player.SteamID;

        gameState.Player.State.Health = 100;
        gameState.Previously.Player.State.Health = 99;

        var health = (int)preview_health_slider.Value;

        await Task.Delay(500);
        if (!ReferenceEquals(gameState, _profileManager.Config.Event.GameState)) return;
        gameState.Player.State.Health = health;
        gameState.Previously.Player.State.Health = 100;
    }

    private async void preview_addkill_hs_Click(object? sender, RoutedEventArgs e)
    {
        if (_profileManager.Config.Event.GameState is not GameStateCsgo gameState)
        {
            return;
        }
        gameState.Provider.SteamID = gameState.Player.SteamID;

        gameState.Previously.Player.State.RoundKills = _previewKills;
        gameState.Player.State.RoundKills = ++_previewKills;
        gameState.Previously.Player.State.RoundKillHS = _previewKillshs;
        gameState.Player.State.RoundKillHS = ++_previewKillshs;

        await SettleKillPreview(gameState);
    }

    private async void preview_addkill_Click(object? sender, RoutedEventArgs e)
    {
        if (_profileManager.Config.Event.GameState is not GameStateCsgo gameState)
        {
            return;
        }
        gameState.Provider.SteamID = gameState.Player.SteamID;

        gameState.Previously.Player.State.RoundKills = _previewKills;
        gameState.Player.State.RoundKills = ++_previewKills;

        await SettleKillPreview(gameState);
    }

    private async void preview_kills_reset_Click(object? sender, RoutedEventArgs e)
    {
        if (_profileManager.Config.Event.GameState is not GameStateCsgo gameState)
        {
            return;
        }
        gameState.Provider.SteamID = gameState.Player.SteamID;

        gameState.Previously.Player.State.RoundKills = _previewKills;
        gameState.Player.State.RoundKills = 0;
        gameState.Previously.Player.State.RoundKillHS = _previewKillshs;
        gameState.Player.State.RoundKillHS = 0;

        _previewKills = 0;
        _previewKillshs = 0;

        await SettleKillPreview(gameState);
    }

    private async Task SettleKillPreview(GameStateCsgo gameState)
    {
        preview_kills_label.Text = $"Kills: {_previewKills} Headshots: {_previewKillshs}";

        var version = ++_killPreviewVersion;
        await Task.Delay(500);
        if (version != _killPreviewVersion || !ReferenceEquals(gameState, _profileManager.Config.Event.GameState)) return;

        gameState.Previously.Player.State.RoundKills = _previewKills;
        gameState.Player.State.RoundKills = _previewKills;
        gameState.Previously.Player.State.RoundKillHS = _previewKillshs;
        gameState.Player.State.RoundKillHS = _previewKillshs;
    }

    private bool UninstallGsi()
    {
        var installPath = SteamUtils.GetGamePath(730);
        if (string.IsNullOrWhiteSpace(installPath)) return false;
        var path = Path.Combine(installPath, "game", "csgo", "cfg", "gamestate_integration_aurora.cfg");

        if (File.Exists(path))
            File.Delete(path);

        return true;
    }
}