using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using AuroraRgb.Settings.Layers;
using AuroraRgb.Utils;
using Microsoft.Win32;
using Application = AuroraRgb.Profiles.Application;

namespace AuroraRgb.Settings.Controls;

/// <summary>
/// Interaction logic for Control_SubProfileManager.xaml
/// </summary>
public partial class Control_ProfileManager
{
    private static ApplicationProfile? Clipboard { get; set; }

    public delegate void ProfileSelectedHandler(ApplicationProfile profile);

    public event ProfileSelectedHandler? ProfileSelected;

    private readonly Dictionary<Application, ApplicationProfile> _lastSelectedProfile = new();

    private Application? FocusedApplication => DataContext as Application;

    public Control_ProfileManager()
    {
        InitializeComponent();
    }

    private void Control_ProfileManager_OnLoaded(object? sender, RoutedEventArgs e)
    {
        lstProfiles.SelectionChanged += lstProfiles_SelectionChanged;

        if (FocusedApplication != null)
        {
            FocusedApplication.ProfileChanged -= UpdateProfiles;
            FocusedApplication.ProfileChanged += UpdateProfiles;
        }
        UpdateProfiles();
    }

    private void Control_ProfileManager_OnUnloaded(object? sender, RoutedEventArgs e)
    {
        lstProfiles.SelectionChanged -= lstProfiles_SelectionChanged;

        if (FocusedApplication != null)
        {
            FocusedApplication.ProfileChanged -= UpdateProfiles;
        }
    }

    private void OnApplicationChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsLoaded)
            return;

        if (e.OldValue is Application previous)
        {
            previous.ProfileChanged -= UpdateProfiles;
            if (lstProfiles.SelectedItem is ApplicationProfile selected)
                _lastSelectedProfile[previous] = selected;
        }

        UpdateProfiles();
        if (e.NewValue is not Application current)
            return;

        current.ProfileChanged += UpdateProfiles;
        if (_lastSelectedProfile.TryGetValue(current, out var remembered) && current.Profiles.Contains(remembered))
            lstProfiles.SelectedItem = remembered;
    }

    private void UpdateProfiles()
    {
        UpdateProfiles(null, EventArgs.Empty);
    }

    private void UpdateProfiles(object? sender, EventArgs e)
    {
        lstProfiles.ItemsSource = FocusedApplication?.Profiles;
        if (lstProfiles.Items.SortDescriptions.Count == 0)
            lstProfiles.Items.SortDescriptions.Add(new SortDescription(nameof(ApplicationProfile.ProfileName), ListSortDirection.Ascending));
        lstProfiles.SelectedItem = FocusedApplication?.Profiles
            .FirstOrDefault(profile => Path.GetFileNameWithoutExtension(profile.ProfileFilepath).Equals(FocusedApplication?.Settings?.SelectedProfile));
    }

    private void lstProfiles_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count != 1) return;
        if (lstProfiles.SelectedItem != null)
        {
            if (lstProfiles.SelectedItem is not ApplicationProfile profile)
                throw new ArgumentException($"Items contained in the ListView must be of type 'ProfileSettings', not '{lstProfiles.SelectedItem.GetType()}'");

            FocusedApplication?.SwitchToProfile(profile);

            ProfileSelected?.Invoke(profile);
            btnDeleteProfile.IsEnabled = true;
        }
        else
            btnDeleteProfile.IsEnabled = false;
    }

    private void btnNewProfile_Click(object? sender, RoutedEventArgs e)
    {
        FocusedApplication?.AddNewProfile();

        lstProfiles.SelectedIndex = lstProfiles.Items.Count - 1;
    }

    private void buttonDeleteProfile_Click(object? sender, EventArgs e)
    {
        if (lstProfiles.SelectedIndex <= -1) return;
        if (FocusedApplication.Profiles.Count == 1)
        {
            MessageBox.Show("You cannot delete the last profile!");
            return;
        }

        if (MessageBox.Show(
                $"Are you sure you want to delete Profile '{((ApplicationProfile)lstProfiles.SelectedItem).ProfileName}'",
                "Confirm action", MessageBoxButton.YesNo, MessageBoxImage.Information) != MessageBoxResult.Yes) return;
        var profile = (ApplicationProfile)lstProfiles.SelectedItem;

        FocusedApplication.DeleteProfile(profile);
    }

    private void btnProfilePath_Click(object? sender, RoutedEventArgs e)
    {
        if (FocusedApplication != null)
        {
            Process.Start("explorer", FocusedApplication.GetProfileFolderPath());
        }
    }


    private void btnProfileReset_Click(object? sender, RoutedEventArgs e)
    {
        var messageBoxText = $"Are you sure you want to reset the \"{FocusedApplication.Profile.ProfileName}\" profile?";
        if (MessageBox.Show(messageBoxText,
                "Are you sure?", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            FocusedApplication?.ResetProfile();
    }

    private void lstProfiles_KeyDown(object? sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            if (e.Key == Key.C)
                btnCopyProfile_Click(sender, EventArgs.Empty);
            else if (e.Key == Key.V)
                btnPasteProfile_Click(sender, EventArgs.Empty);
        }
        else if (e.Key == Key.Delete)
            buttonDeleteProfile_Click(sender, EventArgs.Empty);
    }

    private void Hyperlink_RequestNavigate(object? sender, RequestNavigateEventArgs e)
    {
        Process.Start("explorer", e.Uri.AbsoluteUri);
        e.Handled = true;
    }

    private void UserControl_SizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (e.NewSize.Height < 80)
        {
            textblockDownload.Visibility = Visibility.Collapsed;
            borderBottom.Visibility = Visibility.Collapsed;
        }
        else
        {
            textblockDownload.Visibility = Visibility.Visible;
            borderBottom.Visibility = Visibility.Visible;
        }
    }

    private void btnImportProfile_Click(object? sender, EventArgs e)
    {
        try
        {
            // Create OpenFileDialog 
            var dlg = new OpenFileDialog
            {
                Title = "Import profile",
                // Set filter for file extension and default file extension 
                Filter = "JSON files (*.json)|*.json"
            };

            // Display OpenFileDialog by calling ShowDialog method
            if (dlg.ShowDialog() == true)
                FocusedApplication.ImportProfile(dlg.FileName);
        }
        catch (Exception exception)
        {
            Global.logger.Error(exception, "Profile import error:");
        }
    }

    private void btnExportProfile_Click(object? sender, EventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export profile",
            Filter = "JSON file (*.json)|*.json"
        };

        if (dialog.ShowDialog() == true)
            FocusedApplication.SaveProfile(FocusedApplication.Profile, dialog.FileName);
    }

    private void btnCopyProfile_Click(object? sender, EventArgs e)
    {
        Clipboard = (lstProfiles.SelectedItem as ApplicationProfile)?.TryClone(true) as ApplicationProfile;
    }

    private async void btnPasteProfile_Click(object? sender, EventArgs e)
    {
        Global.isDebug = false;
        if (Clipboard == null) return;

        var src = Clipboard;

        // Since we may be copying from one application to another, we need to re-create an application
        // profile since GTA profiles would not work with Desktop profiles for example.
        var @new = FocusedApplication.AddNewProfile(src.ProfileName + " - Copy");
        @new.TriggerKeybind = src.TriggerKeybind.Clone();
        @new.Layers.Clear();

        // We then need to copy all layers from the layer on the clipboard to this new profile.
        // Check all the layers types to ensure that they can be added to this application (to prevent
        // crashes when copying a layer from an application that has a special layer unique to that app)
        for (var i = 0; i < src.Layers.Count; i++)
            if (FocusedApplication.IsAllowedLayer(src.Layers[i].Handler.GetType()))
                @new.Layers.Add((Layer)src.Layers[i].Clone());

        FocusedApplication.SaveProfiles();
    }
}
