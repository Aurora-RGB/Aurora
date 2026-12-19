using System.Windows.Controls;
using System.Windows.Data;
using AuroraRgb.Utils;
using Xceed.Wpf.Toolkit;

namespace AuroraRgb.Settings.Overrides.Logic;

public partial class Control_TimeAndUnit
{
    public Control_TimeAndUnit()
    {
        InitializeComponent();
        UnitCombo.ItemsSource = EnumUtils.GetEnumItemsSource<TimeUnit>();
    }

    internal Control_TimeAndUnit(object source, string timeProperty, string unitProperty) : this()
    {
        DurationInput.SetBinding(DoubleUpDown.ValueProperty, new Binding(timeProperty) { Source = source, Mode = BindingMode.TwoWay });
        UnitCombo.SetBinding(ComboBox.SelectedValueProperty, new Binding(unitProperty) { Source = source, Mode = BindingMode.TwoWay });
    }
}
