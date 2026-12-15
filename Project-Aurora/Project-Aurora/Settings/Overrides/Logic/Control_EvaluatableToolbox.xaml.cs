using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using AuroraRgb.Controls;
using AuroraRgb.Utils;
using static AuroraRgb.Settings.Overrides.Logic.EvaluatableHelpers;
using TemplateContext = System.Collections.Generic.KeyValuePair<string, AuroraRgb.Settings.Overrides.Logic.IEvaluatable>;

namespace AuroraRgb.Settings.Overrides.Logic;

public partial class Control_EvaluatableToolbox
{
    public sealed record EvaluatableTab(EvaluatableCategory Category, IEnumerable<EvaluatableRegistry.EvaluatableTypeContainer> Items)
    {
        public string Header => Category.GetDescription();
    }

    public Control_EvaluatableToolbox() {
        InitializeComponent();
    }

    /// <summary>Returns a list of all detected evaluatables grouped by their category and also a special marker for the custom templates tab.</summary>
    public IEnumerable<EvaluatableTab> AvailableTabs =>
        EvaluatableRegistry.Get()
            .GroupBy(item => item.Metadata.Category)
            .Select(group => new EvaluatableTab(group.Key, group))
            .Append(new EvaluatableTab(EvaluatableCategory.Custom, []))
            .OrderBy(tab => tab.Category);

    /// <summary>Property that forwards the evaluatable template store from the global config.</summary>
    public ObservableConcurrentDictionary<string, IEvaluatable> TemplateSource => Global.Configuration.EvaluatableTemplates;


    #region New Evaluatable Spawning
    /// <summary>Handler for when the user drags a new evalutable from the list of available evaluatables.</summary>
    private void EvaluatableSpawnerItem_StartDrag(object? sender, MouseEventArgs e, Point initial) {
        if (sender is FrameworkElement { DataContext: EvaluatableRegistry.EvaluatableTypeContainer container })
            DragDrop.DoDragDrop(this, container.Create(), DragDropEffects.Move);
    }
    #endregion


    #region Evaluatable Templates
    /// <summary>Handler for when the user drags an evaluatable out from their list of saved evaluatables.</summary>
    private void EvaluatableTemplateItem_StartDrag(object? sender, MouseEventArgs e, Point initial) {
        if (sender is FrameworkElement { DataContext: TemplateContext template })
            DragDrop.DoDragDrop(this, template.Value.Clone(), DragDropEffects.Move);
    }

    private void EvaluatableTemplateList_DragEnter(object? sender, DragEventArgs e) {
        // Check for an evaluatable in the drag data. Check also the source is non-null (i.e. check it
        // must have come from a placed evaluatable, not from the toolbox or template list).
        if (TryGetData(e.Data, out _, out var source, null) && source != null) {
            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
        } else {
            e.Effects = DragDropEffects.None;
        }
    }

    private void EvaluatableTemplateList_Drop(object? sender, DragEventArgs e) {
        // Check for an evaluatable in the drag data. Check also the source is non-null (i.e. check it
        // must have come from a placed evaluatable, not from the toolbox or template list).
        if (TryGetData(e.Data, out var eval, out var source, null) && source != null && AskUserForName(out var newName))
            TemplateSource[newName] = eval.Clone();
    }

    /// <summary>Asks the user to enter a name for an evaluatable. Returns whether successful (false = user cancel).</summary>
    private bool AskUserForName(out string name, string existingName = null) {
        var confirmName = "";
        var wnd = new Window_Prompt {
            Title = "Enter name",
            Description = "Enter a name to save this evaluatable as a template."
        };
        wnd.Validate = n => {
            // Check name isn't empty
            if (string.IsNullOrWhiteSpace(n)) {
                wnd.ErrorMessage = "Name cannot be empty or only consist of whitespace.";
                return false;

                // If an evaluatable with this name already exists, make the user confirm by clicking okay again.
                // Note that when renaming and an existingName is provided, don't require confirm for renaming
            } else if (TemplateSource.ContainsKey(n) && n != confirmName && (existingName == null || n != existingName)) {
                wnd.ErrorMessage = "A template with this name already exists. Click 'Okay' again to overwrite it.";
                confirmName = n;
                return false;
            }

            return true;
        };

        var res = wnd.ShowDialog() == true;
        name = wnd.Text;
        return res;
    }

    private void RenameTemplateButton_Click(object? sender, MouseButtonEventArgs e) {
        if (sender is not FrameworkElement { DataContext: TemplateContext dc }) return;
        e.Handled = true;
        if (AskUserForName(out var newName, dc.Key) && dc.Key != newName) {
            TemplateSource.Remove(dc.Key);
            TemplateSource[newName] = dc.Value;
        }
    }

    private void DeleteTemplateButton_Click(object? sender, MouseButtonEventArgs e) {
        if (sender is not FrameworkElement { DataContext: TemplateContext dc }) return;
        e.Handled = true;
        if (MessageBox.Show($"Are you sure you wish to remove template '{dc.Key}'? This cannot be undone.", "Confirm delete", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            TemplateSource.Remove(dc.Key);
    }
    #endregion
}


/// <summary>
/// Data template selector for selecting the tab content (since the template evaluatables and default evaluatables require different data templates)
/// </summary>
public class TabContentTemplateSelector : DataTemplateSelector {
    public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
    {
        if (item is not Control_EvaluatableToolbox.EvaluatableTab tab)
        {
            return null;
        }
        var key = tab.Category == EvaluatableCategory.Custom ? "TemplateEvaluatableDT" : "DefaultEvaluatableDT";
        return ((FrameworkElement)container).FindResource(key) as DataTemplate;
    }
}


/// <summary>
/// A converter that extracts the type of evaluatable from a template.
/// </summary>
public class TemplateEvaluatableTypeSelector : IValueConverter {
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value?.GetType().GetGenericParentTypes(typeof(Evaluatable<>))?[0];
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotImplementedException();
}
