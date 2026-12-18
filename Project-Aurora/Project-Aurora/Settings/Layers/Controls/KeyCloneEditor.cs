using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using AuroraRgb.Controls;
using AuroraRgb.Utils;
using Common.Devices;

namespace AuroraRgb.Settings.Layers.Controls;

internal sealed class KeyCloneEditor : UserControl
{
    public static readonly DependencyProperty ClonesProperty = DependencyProperty.Register(
        "Clones", typeof(Dictionary<DeviceKeys, DeviceKeys>), typeof(KeyCloneEditor),
        new PropertyMetadata(null, static (target, _) => ((KeyCloneEditor)target).Refresh()));

    private readonly Control_LedCaptureButton _source = new();
    private readonly Control_LedCaptureButton _target = new();
    private readonly ListBox _list = new() { SelectionMode = SelectionMode.Extended, DisplayMemberPath = "Label", MinHeight = 32 };

    private Dictionary<DeviceKeys, DeviceKeys>? Clones => (Dictionary<DeviceKeys, DeviceKeys>?)GetValue(ClonesProperty);

    public KeyCloneEditor()
    {
        var add = new Button { Content = "Add", VerticalAlignment = VerticalAlignment.Bottom };
        var remove = new Button { Content = "Remove selected", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0) };
        add.Click += (_, _) => AddClone();
        remove.Click += (_, _) => RemoveSelected();

        var pickers = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        pickers.Children.Add(CreatePicker("Source Key", _source));
        pickers.Children.Add(CreatePicker("Destination Key", _target));
        pickers.Children.Add(add);
        var panel = new StackPanel();
        panel.Children.Add(pickers);
        panel.Children.Add(_list);
        panel.Children.Add(remove);
        Content = panel;
    }

    private static StackPanel CreatePicker(string title, Control_LedCaptureButton picker)
    {
        var panel = new StackPanel { MinWidth = 104, Margin = new Thickness(0, 0, 6, 0) };
        panel.Children.Add(new TextBlock { Text = title });
        panel.Children.Add(picker);
        return panel;
    }

    private void AddClone()
    {
        if (_source.DeviceKey is not { } source || _target.DeviceKey is not { } target ||
            source == target || Clones?.TryAdd(target, source) != true)
            return;

        _target.DeviceKey = null;
        Refresh();
    }

    private void RemoveSelected()
    {
        if (Clones is not { } clones)
            return;

        foreach (var row in _list.SelectedItems.OfType<CloneRow>())
            clones.Remove(row.Target);
        Refresh();
    }

    private void Refresh() => _list.ItemsSource = Clones?.Select(pair => new CloneRow(pair.Key,
        $"{pair.Value.GetDescription()} → {pair.Key.GetDescription()}")).ToArray();

    private sealed record CloneRow(DeviceKeys Target, string Label);
}
