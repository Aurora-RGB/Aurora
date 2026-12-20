using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using AuroraRgb.Nodes;
using AuroraRgb.Profiles;
using AuroraRgb.Utils;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AuroraRgb.Settings.Overrides.Logic.Boolean;

[Evaluatable("Boolean Global Variable", category: EvaluatableCategory.Global)]
public partial class Boolean_Variable : BoolCachedEvaluatable
{
    [ObservableProperty]
    public partial Evaluatable<bool> DefaultValue { get; set; } = new BooleanConstant();
    [ObservableProperty]
    public partial Evaluatable<string> VariableName { get; set; } = new StringConstant();
    
    public Boolean_Variable() { }
    
    public Boolean_Variable(Evaluatable<string> variableName, Evaluatable<bool> defaultValue) {
        VariableName = variableName;
        DefaultValue = defaultValue;
    }

    protected override bool Calculate(IGameState gameState)
    {
        var key = VariableName.Evaluate(gameState);
        var defaultValue = DefaultValue.EvaluateBool(gameState);
        return AuroraVariables.Instance.Booleans.GetValueOrDefault(key, defaultValue);
    }

    public override Visual GetControl()
    {
        return new StackPanel { Orientation = Orientation.Horizontal }
            .WithChild(new TextBlock { Text = "Global Variable", FontWeight = FontWeights.Bold, Margin = new Thickness(2, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center })
            .WithChild(new Control_EvaluatablePresenter { EvalType = typeof(string) }
                .WithBinding(Control_EvaluatablePresenter.ExpressionProperty, new Binding(nameof(VariableName)) { Source = this, Mode = BindingMode.TwoWay }))
            .WithChild(new TextBlock { Text = "Default Value", FontWeight = FontWeights.Bold, Margin = new Thickness(2, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center })
            .WithChild(new Control_EvaluatablePresenter { EvalType = typeof(bool) }
                .WithBinding(Control_EvaluatablePresenter.ExpressionProperty, new Binding(nameof(DefaultValue)) { Source = this, Mode = BindingMode.TwoWay }));
    }

    public override Evaluatable<bool> Clone()
    {
        return new Boolean_Variable(VariableName, DefaultValue);
    }
}