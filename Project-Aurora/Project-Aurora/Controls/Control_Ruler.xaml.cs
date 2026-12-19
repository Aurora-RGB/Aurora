using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;

namespace AuroraRgb.Controls;

/// <summary>
/// Interaction logic for Control_Ruler.xaml
/// </summary>
public partial class Control_Ruler
{
    public double MarkSize
    {
        get;
        set
        {
            field = value;
            GenerateRulerMarks(true);
        }
    } = 50.0;

    public bool DisplayNumberCount
    {
        get;
        set
        {
            field = value;
            GenerateRulerMarks(true);
        }
    }

    public string? NumberCountSuffix
    {
        get;
        set
        {
            field = value;
            GenerateRulerMarks(true);
        }
    }

    public bool IsVertical
    {
        get;
        set
        {
            field = value;
            GenerateRulerMarks(true);
        }
    }

    private double _calculatedWidth = 0.0;

    public Control_Ruler()
    {
        InitializeComponent();


        GenerateRulerMarks();
    }

    private void UserControl_SizeChanged(object? sender, SizeChangedEventArgs e)
    {
        GenerateRulerMarks();
    }

    private void GenerateRulerMarks(bool forceRedraw = false)
    {
        if (forceRedraw)
            _calculatedWidth = 0.0;

        var width = ActualWidth;

        if (IsVertical)
            width = ActualHeight;

        if (!(_calculatedWidth < width)) return;
        var existingMarks = (int)(_calculatedWidth / MarkSize);
        var newSizeMarks = (int)(width / MarkSize);

        if (newSizeMarks < existingMarks || forceRedraw)
        {
            gridRulerSpace.Children.Clear();
            existingMarks = 0;
        }

        for (var tickMark = existingMarks; tickMark <= newSizeMarks; tickMark++)
        {
            gridRulerSpace.Children.Add(
                IsVertical
                    ? new Rectangle
                    {
                        Margin = new Thickness(0, MarkSize * tickMark, 0, 0),
                        HorizontalAlignment = HorizontalAlignment.Stretch,
                        VerticalAlignment = VerticalAlignment.Top,
                        Height = 1,
                        MaxHeight = 1,
                        MinHeight = 1,
                        Fill = Foreground
                    }
                    : new Rectangle
                    {
                        Margin = new Thickness(MarkSize * tickMark, 0, 0, 0),
                        HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Stretch,
                        Width = 1,
                        MaxWidth = 1,
                        MinWidth = 1,
                        Fill = Foreground
                    }
            );

            if (DisplayNumberCount && tickMark > 0)
            {
                var thickness = IsVertical
                    ? new Thickness(0, MarkSize * tickMark + 2, 0, 0)
                    : new Thickness(MarkSize * tickMark + 2, 0, 0, 0);
                gridRulerSpace.Children.Add(
                    new TextBlock
                    {
                        Margin = thickness,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Top,
                        Text = $"{tickMark} {(string.IsNullOrWhiteSpace(NumberCountSuffix) ? "" : NumberCountSuffix.TrimStart(' '))}",
                        Foreground = Foreground
                    }
                );
            }
        }

        _calculatedWidth = width;

        gridRulerSpace.Width = width;
    }

    private void UserControl_Loaded(object? sender, RoutedEventArgs e)
    {
        GenerateRulerMarks();
    }
}