using System.Windows.Controls;
using Common.Devices;

namespace AuroraRgb.Controls;

public partial class Control_VariableRegistryEditor
{
    public VariableRegistry? RegisteredVariables
    {
        get;
        set
        {
            field = value;
            UpdateControls();
        }
    }

    public VariableRegistry? VarRegistrySource
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
                return;
            field = value;
            UpdateControls();
        }
    }

    public Control_VariableRegistryEditor()
    {
        InitializeComponent();
    }

    private void UpdateControls()
    {
        StackOptions.Children.Clear();
        if (RegisteredVariables == null || VarRegistrySource == null)
            return;

        foreach (var variableName in RegisteredVariables.GetRegisteredVariableKeys())
        {
            StackOptions.Children.Add(new Control_VariableRegistryItem
            {
                VariableName = variableName,
                VarRegistry = VarRegistrySource,
            });
            StackOptions.Children.Add(new Separator { Height = 5, Opacity = 0 });
        }
    }
}
