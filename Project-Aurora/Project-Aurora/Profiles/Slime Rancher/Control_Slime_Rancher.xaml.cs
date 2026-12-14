using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using AuroraRgb.Profiles.Slime_Rancher.GSI;
using AuroraRgb.Profiles.Slime_Rancher.GSI.Nodes;

namespace AuroraRgb.Profiles.Slime_Rancher;

/// <summary>
/// Interaction logic for Control_Slime_Rancher.xaml
/// </summary>
public partial class Control_Slime_Rancher
{
    private readonly Application _profile;

    public Control_Slime_Rancher(Application profile)
    {
        _profile = profile;

        InitializeComponent();
    }

    #region Overview handlers

    private void GoToSRMLPage_Click(object? sender, RoutedEventArgs e)
    {
        Process.Start("explorer", @"https://www.nexusmods.com/slimerancher/mods/2");
    }

    private void GoToModDownloadPage_Click(object? sender, RoutedEventArgs e)
    {
        Process.Start("explorer", @"https://www.nexusmods.com/slimerancher/mods/18");
    }

    #endregion
        
    #region Preview Handlers
    private GameStateSlimeRancher? State => _profile.Config.Event.GameState as GameStateSlimeRancher;

    private void InGameCh_Checked(object? sender, RoutedEventArgs e)
    {
        if (State is not { } state || sender is not CheckBox checkBox) return;
        if (checkBox.IsChecked == true)
        {
            state.GameState.State = GameStateEnum.InGame;
        }
        else
        {
            state.GameState.State = GameStateEnum.Menu;
        }
    }

    private void HealthSlider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (State is not { } state) return;
        state.Player.Health.Current = (int)e.NewValue;
        state.Player.Health.Max = 100;
    }

    private void EnergySlider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (State is not { } state) return;
        state.Player.Energy.Current = (int)e.NewValue;
        state.Player.Energy.Max = 100;
    }

    private void RadSlider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (State is not { } state) return;
        state.Player.Radiation.Current = (int)e.NewValue;
        state.Player.Radiation.Max = 100;
    }
    #endregion
}