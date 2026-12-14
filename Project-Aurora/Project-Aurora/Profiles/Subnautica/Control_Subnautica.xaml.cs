using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using AuroraRgb.Profiles.Subnautica.GSI;
using Xceed.Wpf.Toolkit;

namespace AuroraRgb.Profiles.Subnautica;

/// <summary>
/// Interaction logic for Control_Subnautica.xaml
/// </summary>
public partial class Control_Subnautica
{
    private readonly Application _profile;

    public Control_Subnautica(Application profile)
    {
        _profile = profile;

        InitializeComponent();
    }

    #region Overview handlers

    private void GoToQModManagerPage_Click(object? sender, RoutedEventArgs e)
    {
        Process.Start("explorer", @"https://www.nexusmods.com/subnautica/mods/16/");
    }

    private void GoToModDownloadPage_Click(object? sender, RoutedEventArgs e)
    {
        Process.Start("explorer", @"https://www.nexusmods.com/subnautica/mods/171");
    }

    #endregion
        
    #region Preview Handlers
    private GameStateSubnautica? State => _profile.Config.Event.GameState as GameStateSubnautica;

    private void InGameCh_Checked(object? sender, RoutedEventArgs e)
    {
        if (State is not { } state || sender is not CheckBox checkBox) return;
        if (checkBox.IsChecked == true)
        {
            state.GameState.GameState = 2;
            state.GameState.InGame = true;
        }
        else
        {
            state.GameState.GameState = 0;
            state.GameState.InGame = false;
        }
    }

    private void HealthSlider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (State is not { } state) return;
        state.Player.Health = (int)e.NewValue;
    }

    private void HungerSlider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (State is not { } state) return;
        state.Player.Food = (int)e.NewValue;
    }

    private void WaterSlider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (State is not { } state) return;
        state.Player.Water = (int)e.NewValue;
    }

    private void Oxygen_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (State is not { } state) return;
        state.Player.OxygenAvailable = (int)e.NewValue;
    }

    private void preview_DepthLevel_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (IsLoaded && sender is IntegerUpDown { Value: int value } && State is { } state)
            state.Player.DepthLevel = value;
    }
    #endregion
}