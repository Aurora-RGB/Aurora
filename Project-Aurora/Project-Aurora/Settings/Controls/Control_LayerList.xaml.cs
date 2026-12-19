using System;
using System.Windows;
using System.Windows.Input;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Utils;

namespace AuroraRgb.Settings.Controls;

public partial class Control_LayerList
{
    private static Layer? Clipboard { get; set; }
    private LayerListViewModel? ViewModel => DataContext as LayerListViewModel;

    public Control_LayerList()
    {
        InitializeComponent();
    }
    #region Methods
    /// <summary>
    /// Adds a new layer to the currently active collection. Will also setup the event listener to make the profile save and set the layer's application.
    /// </summary>
    private void AddLayer(Layer layer) {
        if (ViewModel is not { Application: { } application, Layers: { } layers } model)
        {
            layer.Dispose();
            return;
        }

        layer.SetProfile(application);
        layers.Insert(0, layer);
        model.SelectedLayer = layer;
    }
    #region Event Handlers
    /// <summary>
    /// When the add button is clicked, adds a new default layer.
    /// </summary>
    private void AddButton_Click(object? sender, EventArgs e) {
        AddLayer(new Layer("New layer " + Time.GetMilliSeconds()));
    }
        
    /// <summary>
    /// Creates a clone of the selected layer and sets <see cref="Clipboard"/> to the clone. The reason for cloning is so that should the layer be
    /// changed after copying, the pasted version will not have this changes (as should be expected).
    /// </summary>
    private void CopyButton_Click(object? sender, EventArgs e) {
        Clipboard = (Layer?)ViewModel?.SelectedLayer?.Clone();
    }

    /// <summary>
    /// Checks if the <see cref="Clipboard"/> object is a layer, and if so adds a copy of this layer to the active collection. The reason for taking
    /// a clone of the layer is so that if it was to be pasted again, the two pasted layers don't equal one another (i.e. don't have the same reference).
    /// </summary>
    private void PasteButton_Click(object? sender, EventArgs e)
    {
        // Check if clipboard is layer and also that either: The layer on the clipboard is available to ALL applications OR the layer is available to the current application type.
        // This check is to avoid being able to copy application specific layers to other applications, e.g. prevent copying Minecraft health layer to CSGO.
        if (Clipboard is not { } clipboardLayer || ViewModel?.Application is not { } application) return;
        if (application.IsAllowedLayer(clipboardLayer.Handler.GetType())) {
            var newLayer = (Layer)clipboardLayer.Clone();
            newLayer.Name += " - Copy";
            AddLayer(newLayer);
        } else {
            MessageBox.Show("Cannot use this type of layer on this profile.");
        }
    }

    /// <summary>
    /// Asks the user if they wish to delete the currently selected layer and does so if they press "Yes".
    /// </summary>
    private void DeleteButton_Click(object? sender, EventArgs e)
    {
        if (ViewModel is not { SelectedLayer: { } layer, Layers: { } layers } model || !layers.Contains(layer))
            return;

        if (MessageBox.Show(
                $"Are you sure you want to delete Layer '{layer.Name}'?\n\nYou cannot undo this action.",
                "Confirm delete", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        layers.Remove(layer);
        layer.Dispose();
        model.SelectedLayer = null;
    }
    /// <summary>
    /// Keyboard shortcut listener. Reroutes the call to the relevant button's click handler.
    /// </summary>
    private void ReorderableListBox_KeyDown(object? sender, KeyEventArgs e) {
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) {
            if (e.Key == Key.C)
                CopyButton_Click(sender, EventArgs.Empty);
            else if (e.Key == Key.V)
                PasteButton_Click(sender, EventArgs.Empty);
        } else if (e.Key == Key.Delete)
            DeleteButton_Click(sender, EventArgs.Empty);
    }

    private void UserControl_GotFocus(object? sender, RoutedEventArgs e)
    {
        ViewModel?.SelectFirstLayer();
    }
    #endregion

    #endregion
}
