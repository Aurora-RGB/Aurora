using System.Drawing;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ColorBox.Editing;

public sealed partial class EditorGradientStop(Color color, double offset) : ObservableObject
{
    public Color Color
    {
        get;
        set
        {
            if (field.ToArgb() != value.ToArgb())
                SetProperty(ref field, value);
        }
    } = color;

    [ObservableProperty]
    public partial double Offset { get; set; } = offset;
}
