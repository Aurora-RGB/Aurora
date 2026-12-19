using System;
using System.Windows;
using AuroraRgb.Controls;
using AuroraRgb.Profiles;
using AuroraRgb.Utils;

namespace AuroraRgb.Settings.Overrides.Logic;

public partial class Control_BooleanGSIEnum
{

    public Control_BooleanGSIEnum(BooleanGSIEnum context) {
        InitializeComponent();
        ((FrameworkElement)Content).DataContext = context;
    }

    /// <summary>Updates the enum value dropdown with a list of enum values for the current application and selected variable path.</summary>
    private void UpdateEnumDropDown() {
        var path = EnumPathPicker?.SelectedPath.GsiPath;
        var application = AttachedApplication.GetApplication(this);
        var lookup = application?.ParameterLookup;
        var enumType = path != null && lookup?.IsValidParameter(path, GSIPropertyType.Enum) == true
            ? lookup[path].ClrType
            : null;

        EnumVal.IsEnabled = enumType != null;
        EnumVal.ItemsSource = enumType != null ? EnumUtils.GetEnumItemsSource(enumType) : null;
    }

    // We don't do UpdateEnumDropDown in the constructor because it won't have been added to the visual tree at the point and therefore
    // the attached application property won't be set. If we wait til the control has added to the tree, the property is set.
    private void UserControl_Loaded(object? sender, RoutedEventArgs e) {
        UpdateEnumDropDown();
    }

    // Update the enum dropdown when the user selects a different enum path
    private void GameStateParameterPicker_SelectedPathChanged(object? sender, SelectedPathChangedEventArgs e) {
        UpdateEnumDropDown();
    }
}
