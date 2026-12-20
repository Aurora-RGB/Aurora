using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using AuroraRgb.Profiles;
using AuroraRgb.Utils;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AuroraRgb.Settings.Overrides.Logic;

/// <summary>
/// Logic that compares two strings using a selection of operators.
/// </summary>
[Evaluatable("String Comparison", category: EvaluatableCategory.String)]
public partial class StringComparison : BoolEvaluatable
{

    // Operands and operator
    [ObservableProperty]
    public partial Evaluatable<string> Operand1 { get; set; } = new StringConstant();
    [ObservableProperty]
    public partial Evaluatable<string> Operand2 { get; set; } = new StringConstant();

    [ObservableProperty]
    public partial StringComparisonOperator Operator { get; set; } = StringComparisonOperator.Equal;

    partial void OnOperatorChanging(StringComparisonOperator value) => Invalidate();

    [ObservableProperty]
    public partial bool CaseInsensitive { get; set; }

    partial void OnCaseInsensitiveChanging(bool value) => Invalidate();

    public StringComparison()
    {
    }

    public StringComparison(Evaluatable<string> operand1, string operand2Val, StringComparisonOperator op = StringComparisonOperator.Equal, bool caseInsensitive = false)
    {
        Operand1 = operand1;
        Operand2 = new StringConstant(operand2Val);
        Operator = op;
        CaseInsensitive = caseInsensitive;
    }

    public StringComparison(Evaluatable<string> operand1, Evaluatable<string> operand2, StringComparisonOperator op = StringComparisonOperator.Equal)
    {
        Operand1 = operand1;
        Operand2 = operand2;
        Operator = op;
    }

    // Control allowing the user to edit the comparison
    public override Visual GetControl() => new StackPanel()
        .WithChild(new Control_BinaryOperationHolder(typeof(string), typeof(StringComparisonOperator))
            .WithBinding(Control_BinaryOperationHolder.Operand1Property, new Binding("Operand1") { Source = this, Mode = BindingMode.TwoWay })
            .WithBinding(Control_BinaryOperationHolder.Operand2Property, new Binding("Operand2") { Source = this, Mode = BindingMode.TwoWay })
            .WithBinding(Control_BinaryOperationHolder.SelectedOperatorProperty, new Binding("Operator") { Source = this, Mode = BindingMode.TwoWay }))
        .WithChild(new CheckBox { Content = "Ignore case" }
            .WithBinding(CheckBox.IsCheckedProperty, this, nameof(CaseInsensitive), BindingMode.TwoWay));

    protected override bool IsInvalidatedChild(IGameState gameState) => Operand1.IsInvalidated(gameState) || Operand2.IsInvalidated(gameState);

    /// <summary>Compares the two strings with the given operator</summary>
    protected override bool Execute(IGameState gameState) {
        var op1 = Operand1.Evaluate(gameState);
        var op2 = Operand2.Evaluate(gameState);

        if (CaseInsensitive) {
            op1 = op1.ToLower();
            op2 = op2.ToLower();
        }

        switch (Operator) {
            case StringComparisonOperator.Equal: return op1 == op2;
            case StringComparisonOperator.NotEqual: return op1 != op2;
            case StringComparisonOperator.Before: return string.Compare(op1, op2) < 0;
            case StringComparisonOperator.After: return string.Compare(op1, op2) > 0;
            case StringComparisonOperator.EqualLength: return op1.Length == op2.Length;
            case StringComparisonOperator.ShorterThan: return op1.Length < op2.Length;
            case StringComparisonOperator.LongerThan: return op1.Length > op2.Length;
            case StringComparisonOperator.StartsWith: return op1.StartsWith(op2);
            case StringComparisonOperator.EndsWith: return op1.EndsWith(op2);
            case StringComparisonOperator.Contains: return op1.Contains(op2);
            default: return false;
        }
    }
        
    /// <summary>Clones this StringComparison.</summary>
    public override Evaluatable<bool> Clone() => new StringComparison { Operand1 = Operand1.Clone(), Operand2 = Operand2.Clone(), Operator = Operator, CaseInsensitive = CaseInsensitive };
}