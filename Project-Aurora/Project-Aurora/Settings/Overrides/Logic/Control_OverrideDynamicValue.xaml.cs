using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace AuroraRgb.Settings.Overrides.Logic {
    /// <summary>
    /// Interaction logic for Control_OverrideDynamicValue.xaml
    /// </summary>
    public partial class Control_OverrideDynamicValue : UserControl {

        public OverrideDynamicValue Context { get; }
        public List<Tuple<string, Type, IEvaluatable, string>> Parameters { get; }

        public Control_OverrideDynamicValue(OverrideDynamicValue context) {
            InitializeComponent();
            Context = context;
            // Get a list that contains the label (string), the type of evaluatable (to restrict the list box), the evaluatable itself and the description.
            Parameters = context.ConstructorParameters.Select(kvp => new Tuple<string, Type, IEvaluatable, string>(
                kvp.Key,
                OverrideDynamicValue.TypeDynamicDefMap[context.VarType].ConstructorParameters.First(p => p.Name == kvp.Key).Type,
                kvp.Value,
                OverrideDynamicValue.TypeDynamicDefMap[context.VarType].ConstructorParameters.First(p => p.Name == kvp.Key).Description
            )).ToList();
            DataContext = this;
        }

        private void VariableEvaluatable_ExpressionChanged(object? sender, ExpressionChangeEventArgs e) {
            if (sender is not Control_EvaluatablePresenter presenter || e.NewExpression is not { } expression) return;

            // Item1 refers to the parameter name, used as the key in the IEvaluatable list
            var paramName = ((dynamic)presenter.DataContext).Item1;
            Context.ConstructorParameters[paramName] = expression;
        }
    }

    #region UI converters
    /// <summary>Results in an underline decoration if the given input string is non-null or empty, else returns nothing. Used for the tooltip textblock.</summary>
    public class UnderlineConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            string.IsNullOrWhiteSpace(value?.ToString()) ? null : new TextDecorationCollection(new[] { new TextDecoration() }); // Default decoration is a solid black line, so this is fine
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
    }

    /// <summary>Results in a the hand cursor if the given input string is non-null or empty, else returns nothing. Used for the tooltip textblock.</summary>
    public class CurosrConverter : IValueConverter {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            string.IsNullOrWhiteSpace(value?.ToString()) ? null : Cursors.Help;
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
    }
    #endregion
}
