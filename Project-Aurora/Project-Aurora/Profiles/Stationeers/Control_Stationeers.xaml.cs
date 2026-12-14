using AuroraRgb.Profiles.Stationeers.GSI;
using System.Diagnostics;
using System.Windows;
using Xceed.Wpf.Toolkit;

namespace AuroraRgb.Profiles.Stationeers;

/// <summary>
/// Interaction logic for Control_Subnautica
public partial class Control_Stationeers
{
    private readonly Application _profile;

    public Control_Stationeers(Application profile)
    {
        _profile = profile;

        InitializeComponent();
    }

    #region Overview handlers

    private void GoBepinxExPage_Click(object? sender, RoutedEventArgs e)
    {
        Process.Start("explorer", @"https://github.com/BepInEx/BepInEx/releases");
    }

    private void GoSLPPage_Click(object? sender, RoutedEventArgs e)
    {
        Process.Start("explorer", @"https://github.com/StationeersLaunchPad/StationeersLaunchPad/releases");
    }

    private void GoToModDownloadPage_Click(object? sender, RoutedEventArgs e)
    {
        Process.Start("explorer", @"https://www.nexusmods.com/stationeers/mods/16");
    }
    #endregion

    #region Preview Handlers

    private GameStateStationeers? State => _profile.Config.Event.GameState as GameStateStationeers;

    private void HealthSlider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (State?.Player is { } player)
            player.Health = (int)e.NewValue;
    }

    private void HungerSlider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (State?.Player is { } player)
            player.Food = (int)e.NewValue;
    }

    private void WaterSlider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (State?.Player is { } player)
            player.Water = (int)e.NewValue;
    }

    private void Oxygen_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (State?.Player is { } player)
        {
            player.OxygenTankLevel = (int)e.NewValue;
            player.OxygenTankCapacity = 100;
        }
    }

    private void Waste_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (State?.Player is { } player)
        {
            player.WasteTankLevel = (int)e.NewValue;
            player.WasteTankCapacity = 100;
        }
    }

    private void Fuel_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (State?.Player is { } player)
        {
            player.FuelTankLevel = (int)e.NewValue;
            player.FuelTankCapacity = 100;
        }
    }

    private void Temp_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (State?.Player is { } player)
            player.Temperature = (int)e.NewValue;
    }

    private void Pressure_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (State?.Player is { } player)
            player.Pressure = (int)e.NewValue;
    }


    private void Preview_BatteryLevel_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (IsLoaded && sender is IntegerUpDown { Value: int value } && State?.Player is { } player)
            player.Battery = value;
    }
    #endregion
}