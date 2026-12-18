using System;
using System.Linq;
using System.Windows;

namespace AuroraRgb.Settings.Layers.Controls;

/// <summary>
/// Interaction logic for Control_ParticleLayer.xaml
/// </summary>
public partial class Control_ParticleLayer
{

    private readonly SimpleParticleLayerHandler _handler;

    public Control_ParticleLayer(SimpleParticleLayerHandler context) {
        InitializeComponent();
        DataContext = _handler = context;
        presetsCombo.ItemsSource = ParticleLayerPresets.Presets.Select(kvp => new { Text = kvp.Key, ApplyFunc = kvp.Value });
    }

    private void ApplyButton_Click(object? sender, RoutedEventArgs e) {
        // Applies the selected preset to the layer properties
        if (presetsCombo.SelectedValue is Action<SimpleParticleLayerProperties> apply && MessageBox.Show("Do you wish to apply this preset? Your current configuration will be overwritten.", "Apply Preset", MessageBoxButton.YesNo) == MessageBoxResult.Yes) {
            _handler.Properties.Default();
            apply(_handler.Properties);
            _handler.Properties.OnPropertiesChanged(this);
        }
    }
}
