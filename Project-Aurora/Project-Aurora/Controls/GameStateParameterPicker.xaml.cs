using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Profiles;
using AuroraRgb.Utils;
using Xceed.Wpf.Toolkit;
using Application = AuroraRgb.Profiles.Application;

namespace AuroraRgb.Controls;

public partial class GameStateParameterPicker : INotifyPropertyChanged {

    private bool _updatingNumericEntry;

    public event EventHandler<SelectedPathChangedEventArgs>? SelectedPathChanged;
    public event PropertyChangedEventHandler? PropertyChanged;

    public GameStateParameterPicker() {
        InitializeComponent();
    }

    #region UI Properties
    public VariablePath WorkingPath
    {
        get => field;
        set
        {
            if (Equals(field, value))
                return;

            field = value;
            NotifyChanged(nameof(CurrentParameterListItems), nameof(WorkingPath));
        }
    } = VariablePath.Empty;

    /// <summary>
    /// Gets a list of items that should be displayed in the parameter list (based on the current "parent" variable).
    /// </summary>
    public IEnumerable<GameStateParameterLookupEntry> CurrentParameterListItems =>
        Application is { } application
            ? application.ParameterLookup.Children(WorkingPath.GsiPath, PropertyType)
                .OrderBy(p => !p.IsFolder).ThenBy(p => p.DisplayName)
            : [];
    #endregion

    #region IsOpen Dependency Property
    /// <summary>
    /// Whether or not the dropdown for this picker is open.
    /// </summary>
    public bool IsOpen {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(GameStateParameterPicker),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender,
                static (sender, _) => ((GameStateParameterPicker)sender).NotifyChanged(nameof(IsOpen))));
    #endregion

    #region SelectedPath Dependency Property
    /// <summary>
    /// The path to a GameStateVariable the user has selected.
    /// </summary>
    public VariablePath SelectedPath
    {
        get => (VariablePath?)GetValue(SelectedPathProperty) ?? VariablePath.Empty;
        set => SetValue(SelectedPathProperty, value);
    }

    public static readonly DependencyProperty SelectedPathProperty =
        DependencyProperty.Register(nameof(SelectedPath), typeof(VariablePath), typeof(GameStateParameterPicker),
            new FrameworkPropertyMetadata(VariablePath.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, SelectedPathDPChanged));

    private static void SelectedPathDPChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var picker = (GameStateParameterPicker)sender;
        if (!picker.ValidatePath(picker.SelectedPath))
        {
            picker.SetCurrentValue(SelectedPathProperty, VariablePath.Empty);
            return;
        }

        picker.RefreshSelection();
        picker.NotifyChanged(nameof(SelectedPath));
        picker.SelectedPathChanged?.Invoke(picker,
            new SelectedPathChangedEventArgs((e.OldValue as VariablePath)?.GsiPath ?? "", picker.SelectedPath.GsiPath));
    }

    private void RefreshSelection()
    {
        var path = SelectedPath.GsiPath;
        var number = PropertyType == GSIPropertyType.Number && double.TryParse(path, CultureInfo.InvariantCulture, out var value)
            ? (double?)value
            : null;

        _updatingNumericEntry = true;
        try
        {
            NumericEntry.Value = number;
        }
        finally
        {
            _updatingNumericEntry = false;
        }

        WorkingPath = new VariablePath(GetParentPath(path));
        MainListBox.SelectedValue = path.Length > 0 && number == null ? path : null;
        UpdateDescriptionTextBlock();
    }

    private void UpdateDescriptionTextBlock()
    {
        var folder = Application?.ParameterLookup.Children().FirstOrDefault(l => l.Path == WorkingPath.GsiPath);
        // set description of the selected item
        if (folder is { IsFolder: true })
        {
            DescriptionTextBlock.Text = folder.Description;
        }
        else
        {
            DescriptionTextBlock.Text = string.Empty; // Clear the description if it is not a folder
        }
    }

    #endregion

    #region Application Dependency Property
    /// <summary>
    /// The current application whose context this picker is for. Determines the available variables.
    /// </summary>
    public Application? Application
    {
        get => (Application?)GetValue(ApplicationProperty);
        set => SetValue(ApplicationProperty, value);
    }

    private void UpdateConverterApp()
    {
        var propertyEntryToValueConverter = (PropertyEntryToValueConverter)Resources["EntryToValueConverter"];
        propertyEntryToValueConverter.App = Application;
    }

    public static readonly DependencyProperty ApplicationProperty =
        DependencyProperty.Register(nameof(Application), typeof(Application), typeof(GameStateParameterPicker), new PropertyMetadata(null, ApplicationOrPropertyTypeChange));
    #endregion

    #region PropertyType Dependency Property
    /// <summary>
    /// The types of properties that will be shown to the user.
    /// </summary>
    public GSIPropertyType PropertyType {
        get => (GSIPropertyType)GetValue(PropertyTypeProperty);
        set => SetValue(PropertyTypeProperty, value);
    }

    public static readonly DependencyProperty PropertyTypeProperty =
        DependencyProperty.Register(nameof(PropertyType), typeof(GSIPropertyType), typeof(GameStateParameterPicker), new PropertyMetadata(GSIPropertyType.None, ApplicationOrPropertyTypeChange));

    public static void ApplicationOrPropertyTypeChange(DependencyObject sender, DependencyPropertyChangedEventArgs e) {
        var picker = (GameStateParameterPicker)sender;
        if (e.Property == ApplicationProperty)
            picker.UpdateConverterApp();

        if (!picker.ValidatePath(picker.SelectedPath))
            picker.SetCurrentValue(SelectedPathProperty, VariablePath.Empty);
        else
            picker.RefreshSelection();

        picker.NotifyChanged(nameof(CurrentParameterListItems), e.Property.Name);
    }
    #endregion

    /// <summary>
    /// Determines if the selected path is a valid one (i.e. it is a number or a valid variable in the current application context).
    /// If the current application context is null (i.e. not yet loaded), the path is assumed to be valid.
    /// </summary>
    private bool ValidatePath(VariablePath path) =>
        // If application parameter context doesn't exist or there is no set type, assume non loaded and allow the path
        Application?.ParameterLookup == null || PropertyType == GSIPropertyType.None
                                             // An empty path is fine
                                             || string.IsNullOrEmpty(path.GsiPath)
                                             // If we're in number mode, allow the selected path to be a double
                                             || (PropertyType == GSIPropertyType.Number && double.TryParse(path.GsiPath, CultureInfo.InvariantCulture, out _))
                                             // If not in number mode, must be a valid path and have the same type as the expected property type
                                             || (Application?.ParameterLookup.IsValidParameter(path.GsiPath, PropertyType) ?? false);

    #region Animation
    /// <summary>Animates the list boxes.</summary>
    /// <param name="dx">Direction of animation. -1 for previous, 1 for next.</param>
    private void Animate(int dx) {
        var auxillaryScrollViewer = AuxillaryListbox.FindChildOfType<ScrollViewer>();
        var mainScrollViewer = MainListBox.FindChildOfType<ScrollViewer>();
        auxillaryScrollViewer.ScrollToVerticalOffset(mainScrollViewer.VerticalOffset);

        // Move the aux to the centre and move the main to the side of it
        SetTransformRelativeOffset(MainListBox, dx);
        SetTransformRelativeOffset(MainListBox, 0);

        // Animate the aux moving away and the main moving in
        CreateStoryboard(dx, 0, MainListBox).Begin();
        CreateStoryboard(0, -dx, AuxillaryListbox).Begin();
    }

    /// <summary>Creates a storyboard animation that changes the TransformRelativeOffsetProperty property from `fromX` to `toX` for the given target.</summary>
    private Storyboard CreateStoryboard(int from, int to, UIElement target) {
        var sb = new Storyboard {
            Children = new TimelineCollection(new[] {
                new DoubleAnimation(from, to, new Duration(new TimeSpan(0, 0, 0, 0, 300))) {
                    EasingFunction = new PowerEase { EasingMode = EasingMode.EaseInOut }
                }
            })
        };
        Storyboard.SetTarget(sb, target);
        Storyboard.SetTargetProperty(sb, new PropertyPath(TransformRelativeOffsetProperty));
        return sb;
    }

    #region TransformRelativeOffset Attached Property
    public static double GetTransformRelativeOffset(DependencyObject obj) => (double)obj.GetValue(TransformRelativeOffsetProperty);
    public static void SetTransformRelativeOffset(DependencyObject obj, double value) => obj.SetValue(TransformRelativeOffsetProperty, value);

    public static readonly DependencyProperty TransformRelativeOffsetProperty =
        DependencyProperty.RegisterAttached("TransformRelativeOffset", typeof(double), typeof(GameStateParameterPicker), new PropertyMetadata(0d));
    #endregion
    #endregion

    #region Event Handlers
    private void BackBtn_Click(object? sender, RoutedEventArgs e) {
        if (!string.IsNullOrEmpty(WorkingPath.GsiPath)) {
            // Make the aux list box take on the same items as the current one so that when animated (since the aux is moved to the middle first) it looks natural
            AuxillaryListbox.ItemsSource = CurrentParameterListItems;

            Animate(-1);
            GoUp(); // Remove the last "directory" off the working path
        }
    }

    private void MainListBox_PreviewMouseLeftButtonDown(object? sender, MouseButtonEventArgs e) {
        /* The reason this is a PreviewMouseLeftButtonDown event rather than using a SelectionChanged event is because I was having issues where when the next items
         * were loaded it was immediately selecting the first item and then selecting a path the user didn't click. There is no click event available for the ListBox
         * so that was out of the question. Next I tried double click but it was counter-intuitive as items were being selected by not actually chosen, which could
         * easily confuse users. It also felt unresponsive as it would be a few hundred milliseconds after the double click that it actually called this method.
         * Finally preview left down was chosen as, after a bit of tweaking, it seemed to work properly - felt responsive and didn't repeatedly select new items. The
         * only real downside of this is that the user can't use the up and down arrows to change the selected item but I think that's a small price to pay.
         * Side note: THIS PICKER HAS TAKEN ME SO DAMN LONG TO MAKE. Probably longer than the actual GSI plugin system itself.... But hey, I'm proud of it. */

        // Element selection code is adapted from http://kevin-berridge.blogspot.com/2008/06/wpf-listboxitem-double-click.html
        var el = (UIElement)MainListBox.InputHitTest(e.GetPosition(MainListBox));
        while (el != null && el != MainListBox) {
            if (el is ListBoxItem item && item.DataContext is GameStateParameterLookupEntry itemContext) {

                // Copy the current list items to the aux list box incase the list box is animated later. This must be done BEFORE changing workingpath
                AuxillaryListbox.ItemsSource = CurrentParameterListItems;

                if (itemContext.IsFolder) {
                    // If the user selected a directory, animate the box.
                    WorkingPath = new VariablePath(itemContext.Path);
                    UpdateDescriptionTextBlock();
                    Animate(1);

                } else {
                    // Otherwise if the user selected a parameter, update the SelectedPath Dependency Property (which will fire a change event).
                    SetCurrentValue(SelectedPathProperty, new VariablePath(itemContext.Path));
                }
            }
            el = (UIElement)VisualTreeHelper.GetParent(el);
        }
    }

    private void NumericEntry_ValueChanged(object? sender, RoutedPropertyChangedEventArgs<object> e) {
        if (_updatingNumericEntry || sender is not DoubleUpDown { Value: { } value })
            return;

        SetCurrentValue(SelectedPathProperty, new VariablePath(value.ToString(CultureInfo.InvariantCulture)));
    }
    #endregion

    /// <summary>
    /// Removes the last parameter or folder from the working path.
    /// </summary>
    private void GoUp()
    {
        WorkingPath = new VariablePath(GetParentPath(WorkingPath.GsiPath));
        UpdateDescriptionTextBlock();
    }

    private static string GetParentPath(string path) => path[..Math.Max(0, path.LastIndexOf('/'))];

    private void NotifyChanged(params string[] propNames) {
        foreach (var prop in propNames)
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }

    private void GameStateParameterPicker_OnLoaded(object? sender, RoutedEventArgs e)
    {
        UpdateConverterApp();
    }

    private void Popup_OnOpened(object? sender, EventArgs e) => RefreshSelection();

    private void PinButton_Click(object? sender, RoutedEventArgs e)
    {
        if (Popup.StaysOpen)
        {
            Popup.StaysOpen = false;
            Popup.IsOpen = false;
            PinButton.Content = "\ud83d\udccc";
        }
        else
        {
            Popup.StaysOpen = true;
            PinButton.Content = "X";
            PinButton.BorderBrush = new SolidColorBrush(Colors.Green);
        }
    }
}


/// <summary>
/// EventArgs for an event that is thrown when the selected path of a <see cref="GameStateParameterPicker"/> changes.
/// </summary>
public class SelectedPathChangedEventArgs : EventArgs {

    public SelectedPathChangedEventArgs(string oldPath, string newPath) {
        OldPath = oldPath;
        NewPath = newPath;
    }

    public string OldPath { get; }
    public string NewPath { get; }
}


/// <summary>
/// Converter that checks to see if a string is null or whitespace. Returns true if it HAS A VALUE, or false if it IS NULL/WHITESPACE.
/// </summary>
public class IsStringNotNullOrWhitespaceConverter : IValueConverter {
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => !string.IsNullOrWhiteSpace(value?.ToString());
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => new NotImplementedException();
}


/// <summary>
/// Converter that converts a PropertyType enum value to a GridLength. Used for binding onto one of the row definition properties to hide a row when
/// the property type is anything other than <see cref="GSIPropertyType.Number" />.
/// </summary>
public class PropertyTypeToGridLengthConverter : IValueConverter {
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => new GridLength(0, (GSIPropertyType)value == GSIPropertyType.Number ? GridUnitType.Auto : GridUnitType.Pixel);
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => new NotImplementedException();
}

public class PropertyEntryToValueConverter : IValueConverter
{
    public Application? App { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not GameStateParameterLookupEntry entry)
        {
            return "value is not GameStateParameterLookupEntry";
        }

        if (App is not { } application)
        {
            return "param is not Application";
        }

        return GetValue(entry, application);
    }

    private string GetValue(GameStateParameterLookupEntry entry, Application application)
    {
        if (entry.IsFolder)
        {
            return string.Empty;
        }

        var gameState = application.LightEvent.GameState;
        return gameState.ResolvePropertyPath(new VariablePath(entry.Path))?.ToString() ?? string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => new NotImplementedException();
}


/// <summary>
/// A binding that will create a <see cref="TranslateTransform"/> based on the target's TransformRelativeOffset. The value will be relative to the
/// size of the element (e.g. if the element's width is 150 and the TransformRelativeOffset is 0.5, then the TranslateTransform's X will be 75).
/// </summary>
public class DoubleToRelativeTransformOffset : MultiBinding {

    public DoubleToRelativeTransformOffset() {
        Bindings.Add(new Binding("ActualWidth") { RelativeSource = new RelativeSource(RelativeSourceMode.Self) });
        Bindings.Add(new Binding() { Path = new PropertyPath(GameStateParameterPicker.TransformRelativeOffsetProperty), RelativeSource = new RelativeSource(RelativeSourceMode.Self) });
        Converter = new Conv();
    }

    class Conv : IMultiValueConverter {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => new TranslateTransform((double)values[0] * (double)values[1], 0);
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotImplementedException();
    }
}
