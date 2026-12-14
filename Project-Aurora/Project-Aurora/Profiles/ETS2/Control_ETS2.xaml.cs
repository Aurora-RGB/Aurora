using System.Diagnostics;
using System.IO;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using AuroraRgb.Profiles.ETS2.GSI;
using AuroraRgb.Utils.Steam;

namespace AuroraRgb.Profiles.ETS2;

/// <summary>
/// Interaction logic for Control_ETS2.xaml
/// </summary>
public partial class Ets2
{
    private readonly Application _profileManager;

    private BlinkerComboBoxStates _selectedBlinkerMode = BlinkerComboBoxStates.None;
    private readonly Timer _blinkerTimer = new(500);

    public Ets2(Application profile) {
        _profileManager = profile;

        InitializeComponent();

        PopulateComboBoxes();

        _blinkerTimer.Elapsed += BlinkerTimer_Elapsed;
    }

    private GameState_ETS2 GameState => (GameState_ETS2)_profileManager.Config.Event.GameState;

    /// <summary>
    /// Installs either the 32-bit or 64-bit version of the Telemetry Server DLL.
    /// </summary>
    /// <param name="x64">Install 64-bit (true) or 32-bit (false)?</param>
    private bool InstallDll(bool x64) {
        var gamePath = SteamUtils.GetGamePath(227300);
        if (string.IsNullOrWhiteSpace(gamePath))
            return false;
            
        var pluginDirectory = Path.Combine(gamePath, "bin", x64 ? "win_x64" : "win_x86", "plugins");
        Directory.CreateDirectory(pluginDirectory);
        var installPath = Path.Combine(pluginDirectory, "ets2-telemetry-server.dll");

        var resource = x64
            ? EmbeddedResource_Profiles_ETS2_GSI.ets2_telemetry_server_x64_dll
            : EmbeddedResource_Profiles_ETS2_GSI.ets2_telemetry_server_x86_dll;
        using var sourceDll = resource.GetStream();
        using var destination = File.Create(installPath);
        sourceDll.CopyTo(destination);

        return true;
    }

    private void install_button_Click(object? sender, RoutedEventArgs e) {
        if (!InstallDll(true)) {
            MessageBox.Show("64-bit ETS2 Telemetry Server DLL installed failed.");
        } else if (!InstallDll(false)) {
            MessageBox.Show("32-bit ETS2 Telemetry Server DLL installed failed.");
        } else {
            MessageBox.Show("ETS2 Telemetry Server DLLs installed successfully.");
        }
    }

    private void uninstall_button_Click(object? sender, RoutedEventArgs e) {
        var gamePath = SteamUtils.GetGamePath(227300);
        if (string.IsNullOrWhiteSpace(gamePath)) return;
        var x86Path = Path.Combine(gamePath, "bin", "win_x86", "plugins", "ets2-telemetry-server.dll");
        var x64Path = Path.Combine(gamePath, "bin", "win_x64", "plugins", "ets2-telemetry-server.dll");
        if (File.Exists(x64Path))
            File.Delete(x64Path);
        if (File.Exists(x86Path))
            File.Delete(x86Path);
        MessageBox.Show("ETS2 Telemetry Server DLLs uninstalled successfully.");
    }

    private void visit_ets2ts_button_Click(object? sender, RoutedEventArgs e) {
        Process.Start("explorer", "https://github.com/Funbit/ets2-telemetry-server");
    }


    // -------------------- //
    // --- Preview Tab --- //
    // ------------------ //
    private void PopulateComboBoxes() {
        truckPowerState.Items.Add(TruckPowerComboBoxStates.Off);
        truckPowerState.Items.Add(TruckPowerComboBoxStates.Electric);
        truckPowerState.Items.Add(TruckPowerComboBoxStates.Engine);

        lights.Items.Add(LightComboBoxStates.Off);
        lights.Items.Add(LightComboBoxStates.ParkingLights);
        lights.Items.Add(LightComboBoxStates.LowBeam);
        lights.Items.Add(LightComboBoxStates.HighBeam);

        blinkers.Items.Add(BlinkerComboBoxStates.None);
        blinkers.Items.Add(BlinkerComboBoxStates.Left);
        blinkers.Items.Add(BlinkerComboBoxStates.Right);
        blinkers.Items.Add(BlinkerComboBoxStates.Hazard);
    }

    private void truckPowerState_SelectionChanged(object? sender, SelectionChangedEventArgs e) {
        if (sender is not ComboBox { SelectedItem: TruckPowerComboBoxStates selected }) return;
        GameState._memdat.value.electricEnabled = BoolToByte(selected != TruckPowerComboBoxStates.Off); // Electric is true for both electric and engine states
        GameState._memdat.value.engineEnabled = BoolToByte(selected == TruckPowerComboBoxStates.Engine);
    }

    private void lights_SelectionChanged(object? sender, SelectionChangedEventArgs e) {
        if (sender is not ComboBox { SelectedItem: LightComboBoxStates selected }) return;
        GameState._memdat.value.lightsParking = BoolToByte(selected == LightComboBoxStates.ParkingLights); // Parking light only comes on when the parking lights are on
        GameState._memdat.value.lightsBeamLow = BoolToByte(selected == LightComboBoxStates.LowBeam || selected == LightComboBoxStates.HighBeam); // Low beam light is on when the low beam is on OR when high beam is on
        GameState._memdat.value.lightsBeamHigh = BoolToByte(selected == LightComboBoxStates.HighBeam); // Highbeam only on when high beam is on
    }

    private void blinkers_SelectionChanged(object? sender, SelectionChangedEventArgs e) {
        if (sender is not ComboBox { SelectedItem: BlinkerComboBoxStates selected }) return;
        _selectedBlinkerMode = selected;
        if (_selectedBlinkerMode == BlinkerComboBoxStates.None) {
            _blinkerTimer.Stop();
            SetLeftBlinker(false);
            SetRightBlinker(false);
        } else {
            _blinkerTimer.Stop(); // Stop then start to reset the timer (so if we change from left to right for example, we don't have a partial phase)
            _blinkerTimer.Start();
            // Immediately start the blinkers (as happens in the actual game and real life)
            SetLeftBlinker(_selectedBlinkerMode == BlinkerComboBoxStates.Left || _selectedBlinkerMode == BlinkerComboBoxStates.Hazard);
            SetRightBlinker(_selectedBlinkerMode == BlinkerComboBoxStates.Right || _selectedBlinkerMode == BlinkerComboBoxStates.Hazard);
        }
    }

    private void BlinkerTimer_Elapsed(object? sender, ElapsedEventArgs e) {
        // When the timer ticks, toggle the hazard lights based on the selected blinker mode
        if (_selectedBlinkerMode == BlinkerComboBoxStates.Left || _selectedBlinkerMode == BlinkerComboBoxStates.Hazard)
            SetLeftBlinker();
        if (_selectedBlinkerMode == BlinkerComboBoxStates.Right || _selectedBlinkerMode == BlinkerComboBoxStates.Hazard)
            SetRightBlinker();
    }

    /// <summary>Sets or toggles the left blinker flag. Set v to null to toggle or a boolean to set to that value.</summary>
    private void SetLeftBlinker(bool? v=null) {
        var newState = v.HasValue ? v.Value : GameState._memdat.value.blinkerLeftOn == 0;
        GameState._memdat.value.blinkerLeftOn = (byte)(newState ? 1 : 0);
    }

    /// <summary>Sets or toggles the left blinker flag. Set v to null to toggle or a boolean to set to that value.</summary>
    private void SetRightBlinker(bool? v=null) {
        var newState = v.HasValue ? v.Value : GameState._memdat.value.blinkerRightOn == 0;
        GameState._memdat.value.blinkerRightOn = (byte)(newState ? 1 : 0);
    }

    private void beacon_Checked(object? sender, RoutedEventArgs e) {
        if (sender is not CheckBox checkBox) return;
        GameState._memdat.value.lightsBeacon = BoolToByte(checkBox.IsChecked);
    }

    private void trailerAttached_Checked(object? sender, RoutedEventArgs e) {
        if (sender is not CheckBox checkBox) return;
        GameState._memdat.value.trailer_attached = BoolToByte(checkBox.IsChecked);
    }

    private void cruiseControl_Checked(object? sender, RoutedEventArgs e) {
        if (sender is not CheckBox checkBox) return;
        GameState._memdat.value.cruiseControlSpeed = BoolToByte(checkBox.IsChecked);
    }

    private void throttleSlider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e) {
        GameState._memdat.value.gameThrottle = (float)e.NewValue;
    }

    private void brakeSlider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e) {
        GameState._memdat.value.gameBrake = (float)e.NewValue;
    }

    private void engineRpmSlider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e) {
        GameState._memdat.value.engineRpm = (float)e.NewValue;
        GameState._memdat.value.engineRpmMax = 1f;
    }

    private void handbrake_Checked(object? sender, RoutedEventArgs e) {
        if (sender is not CheckBox checkBox) return;
        GameState._memdat.value.parkBrake = BoolToByte(checkBox.IsChecked);
    }

    private void fuelSlider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e) {
        GameState._memdat.value.fuel = (float)e.NewValue;
        GameState._memdat.value.fuelCapacity = 1;
    }

    private void airSlider_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<double> e) {
        GameState._memdat.value.airPressure = (float)e.NewValue * GameState.Truck.airPressureMax;
    }

    private byte BoolToByte(bool? v) {
        return (byte)(v.HasValue && v.Value ? 1 : 0);
    }
}

enum TruckPowerComboBoxStates {
    Off, Electric, Engine
}

enum LightComboBoxStates {
    Off, ParkingLights, LowBeam, HighBeam
}

enum BlinkerComboBoxStates {
    None, Left, Right, Hazard
}
