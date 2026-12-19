using System.Windows.Media;

namespace AuroraRgb.Controls;

public partial class Control_DeviceHint
{
    public string Text
    {
        get => HintText.Text;
        set => HintText.Text = value;
    }

    public Brush CircleBackground
    {
        get => HintBorder.Background;
        set => HintBorder.Background = value;
    }

    public string? HintTooltip
    {
        get => HintBorder.ToolTip as string;
        set => HintBorder.ToolTip = value;
    }

    public Control_DeviceHint()
    {
        InitializeComponent();
    }
}
