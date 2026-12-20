using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using AuroraRgb.Nodes;
using AuroraRgb.Profiles;
using AuroraRgb.Utils;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AuroraRgb.Settings.Overrides.Logic.Number;

[Evaluatable("Number Global Variable", category: EvaluatableCategory.Global)]
public partial class Number_Variable : DoubleCachedEvaluatable
{
    [ObservableProperty]
    public partial Evaluatable<double> DefaultValue { get; set; } = new NumberConstant();
    [ObservableProperty]
    public partial Evaluatable<string> VariableName { get; set; } = new StringConstant();
    
    public Number_Variable() { }
    
    public Number_Variable(Evaluatable<string> variableName, Evaluatable<double> defaultValue) {
        VariableName = variableName;
        DefaultValue = defaultValue;
    }

    protected override double Calculate(IGameState gameState)
    {
        var key = VariableName.Evaluate(gameState);
        return AuroraVariables.Instance.Numbers.TryGetValue(key, out var val) ? val : DefaultValue.EvaluateDouble(gameState);
    }

    public override Visual GetControl()
    {
        return new StackPanel { Orientation = Orientation.Horizontal }
            .WithChild(new TextBlock { Text = "Global Variable", FontWeight = FontWeights.Bold, Margin = new Thickness(2, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center })
            .WithChild(new Control_EvaluatablePresenter { EvalType = typeof(string) }
                .WithBinding(Control_EvaluatablePresenter.ExpressionProperty, new Binding(nameof(VariableName)) { Source = this, Mode = BindingMode.TwoWay }))
            .WithChild(new TextBlock { Text = "Default Value", FontWeight = FontWeights.Bold, Margin = new Thickness(2, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center })
            .WithChild(new Control_EvaluatablePresenter { EvalType = typeof(double) }
                .WithBinding(Control_EvaluatablePresenter.ExpressionProperty, new Binding(nameof(DefaultValue)) { Source = this, Mode = BindingMode.TwoWay }));
    }

    public override Evaluatable<double> Clone()
    {
        return new Number_Variable(VariableName, DefaultValue);
    }
}