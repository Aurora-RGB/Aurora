using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using AuroraRgb.Controls;
using Common.Devices;

namespace AuroraRgb.Settings.Layers.Controls;

internal sealed class KeySlotsEditor : UserControl
{
    public static readonly DependencyProperty KeysProperty = DependencyProperty.Register(
        "Keys", typeof(List<DeviceKeys>), typeof(KeySlotsEditor),
        new PropertyMetadata(null, static (target, _) => ((KeySlotsEditor)target).Refresh()));

    private readonly Control_LedCaptureButton[] _buttons;
    private bool _refreshing;

    private List<DeviceKeys>? Keys => (List<DeviceKeys>?)GetValue(KeysProperty);

    public KeySlotsEditor(string[] labels)
    {
        _buttons = new Control_LedCaptureButton[labels.Length];
        var panel = new WrapPanel { MaxWidth = 390 };
        for (var index = 0; index < labels.Length; index++)
        {
            var slot = index;
            var button = new Control_LedCaptureButton();
            button.DeviceKeyChanged += (_, args) => AssignKey(slot, args.DeviceKey);
            _buttons[slot] = button;

            var entry = new StackPanel { Width = 90, Margin = new Thickness(0, 0, 6, 6) };
            entry.Children.Add(new TextBlock { Text = labels[slot] });
            entry.Children.Add(button);
            panel.Children.Add(entry);
        }
        Content = panel;
    }

    private void Refresh()
    {
        _refreshing = true;
        try
        {
            var keys = Keys;
            for (var index = 0; index < _buttons.Length; index++)
                _buttons[index].DeviceKey = keys != null && keys.Count > index ? keys[index] : DeviceKeys.NONE;
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void AssignKey(int slot, DeviceKeys? key)
    {
        if (_refreshing || key == null || Keys is not { } keys)
            return;

        while (keys.Count <= slot)
            keys.Add(DeviceKeys.NONE);
        keys[slot] = key.Value;
    }
}
