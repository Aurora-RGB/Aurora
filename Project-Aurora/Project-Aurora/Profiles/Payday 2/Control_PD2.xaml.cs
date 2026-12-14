using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using AuroraRgb.Profiles.Payday_2.GSI;
using AuroraRgb.Profiles.Payday_2.GSI.Nodes;

namespace AuroraRgb.Profiles.Payday_2;

/// <summary>
/// Interaction logic for Control_PD2.xaml
/// </summary>
public partial class Pd2
{
    private readonly Application _profileManager;

    public Pd2(Application profile)
    {
        _profileManager = profile;
        InitializeComponent();
    }

    private void get_hook_button_Click(object? sender, RoutedEventArgs e)
    {
        Process.Start("explorer", @"https://superblt.znix.xyz/");
    }

    private async void install_mod_button_Click(object? sender, RoutedEventArgs e)
    {
        InstallModButton.IsEnabled = false;
        var errorMessage = await Pd2GsiUtils.InstallMod();
        if (errorMessage != null)
        {
            MessageBox.Show(errorMessage);
        }
        else
        {
            MessageBox.Show("GSI for Payday 2 installed.");
        }
        InstallModButton.IsEnabled = true;
    }

    private void preview_gamestate_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_profileManager.Config.Event.GameState is not GameState_PD2 state) return;
        if (!IsLoaded || sender is not ComboBox { SelectedValue: GameStates selected }) return;
        state.Game.State = selected;
    }

    private void preview_levelphase_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_profileManager.Config.Event.GameState is not GameState_PD2 state) return;
        if (!IsLoaded || sender is not ComboBox { SelectedValue: LevelPhase selected }) return;
        state.Level.Phase = selected;
    }

    private void preview_playerstate_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_profileManager.Config.Event.GameState is not GameState_PD2 state) return;
        if (!IsLoaded || sender is not ComboBox { SelectedValue: PlayerState selected }) return;
        state.Players.LocalPlayer.State = selected;
    }

    private void preview_health_slider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_profileManager.Config.Event.GameState is not GameState_PD2 state) return;
        var hpVal = (int)e.NewValue;
        if (preview_health_amount is not Label) return;
        preview_health_amount.Content = hpVal + "%";
        state.Players.LocalPlayer.Health.Current = hpVal;
        state.Players.LocalPlayer.Health.Max = 100;
    }

    private void preview_ammo_slider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_profileManager.Config.Event.GameState is not GameState_PD2 state) return;
        var ammoVal = (int)e.NewValue;
        if (preview_ammo_amount is not Label) return;
        preview_ammo_amount.Content = ammoVal + "%";
        state.Players.LocalPlayer.SelectedWeapon.Current_Clip = ammoVal;
        state.Players.LocalPlayer.SelectedWeapon.Max_Clip = 100;
    }

    private void preview_suspicion_slider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_profileManager.Config.Event.GameState is not GameState_PD2 state) return;
        var suspVal = (float)e.NewValue;
        if (preview_suspicion_amount is not Label) return;
        preview_suspicion_amount.Content = (int)suspVal + "%";
        state.Players.LocalPlayer.SuspicionAmount = suspVal / 100.0f;
    }

    private void preview_flashbang_slider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_profileManager.Config.Event.GameState is not GameState_PD2 state) return;
        var flashVal = (float)e.NewValue;
        if (preview_flashbang_amount is not Label) return;
        preview_flashbang_amount.Content = (int)flashVal + "%";
        state.Players.LocalPlayer.FlashAmount = flashVal / 100.0f;
    }

    private void preview_swansong_Checked(object? sender, RoutedEventArgs e)
    {
        if (_profileManager.Config.Event.GameState is not GameState_PD2 state) return;
        if (!IsLoaded || sender is not CheckBox { IsChecked: not null } checkBox) return;
        state.Players.LocalPlayer.SwanSong = checkBox.IsChecked.Value;
    }

    private void get_lib_button_Click(object? sender, RoutedEventArgs e)
    {
        Process.Start("explorer", @"https://github.com/simon-wh/PAYDAY-2-BeardLib");
    }
}