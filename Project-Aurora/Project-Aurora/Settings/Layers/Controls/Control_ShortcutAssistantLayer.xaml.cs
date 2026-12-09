using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using AuroraRgb.Controls;
using Button = System.Windows.Controls.Button;
using ComboBox = System.Windows.Controls.ComboBox;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using MenuItem = System.Windows.Controls.MenuItem;

namespace AuroraRgb.Settings.Layers.Controls;

/// <summary>
/// Interaction logic for Control_ShortcutAssistantLayer.xaml
/// </summary>
public partial class ControlShortcutAssistantLayer
{
    private readonly List<IShortcut> _predefinedShortcuts = [];

    private readonly Button _buttonAddNewShortcut = new() {
        Content = "New shortcut",
        HorizontalAlignment = HorizontalAlignment.Center
    };

    protected ControlShortcutAssistantLayer()
    {
        InitializeComponent();
        CreateDefaults();

        PopulatePresets();

        _buttonAddNewShortcut.Click += ButtonAddNewShortcut_Click;

        Loaded += (_, _) => { SetSettings(); };
    }

    public ControlShortcutAssistantLayer(ShortcutAssistantLayerHandler dataContext) : this()
    {
        DataContext = dataContext;
    }

    private void SetSettings()
    {
        comboboxPresentationType.SelectedValue = ((ShortcutAssistantLayerHandler)DataContext).Properties.PresentationType;

        stackPanelShortcuts.Children.Clear();
        foreach(var keyb in ((ShortcutAssistantLayerHandler)DataContext).Properties.ShortcutKeys)
        {
            AddKeybind(keyb);
        }
        AddStackPanelButton();
    }
    private void PopulatePresets(MenuItem? item = null, ShortcutNode? node = null)
    {
        var currentItem = item ?? menuPresets;
        foreach (var shortcut in node?.Children ?? _predefinedShortcuts)
        {
            var newItem = new MenuItem { Header = shortcut.Title, Tag = shortcut };
            newItem.Click += ShortcutPresetClick;
            if (shortcut is ShortcutNode shortcutNode)
                PopulatePresets(newItem, shortcutNode);
            currentItem.Items.Add(newItem);
        }
    }

    private void ShortcutPresetClick(object? sender, RoutedEventArgs e)
    {
        IShortcut? shortcut;
        if ((shortcut = (e.OriginalSource as MenuItem)?.Tag as IShortcut) == null) return;
        var layer = (ShortcutAssistantLayerHandler)DataContext;
        layer.Properties.ShortcutKeys = shortcut switch
        {
            ShortcutNode shortcutNode => shortcutNode.GetShortcuts(),
            ShortcutGroup shortcutGroup => shortcutGroup.Shortcuts ?? [],
            _ => layer.Properties.ShortcutKeys
        };
        SetSettings();
        e.Handled = true;
    }

    private void ButtonRemoveKeybind_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: DockPanel buttonTag }) return;
        stackPanelShortcuts.Children.Remove(buttonTag);
        ApplySettings();
    }

    private void ButtonAddNewShortcut_Click(object? sender, RoutedEventArgs e)
    {
        stackPanelShortcuts.Children.Remove(_buttonAddNewShortcut);

        AddKeybind(new Keybind());

        AddStackPanelButton();
    }

    private void AddKeybind(Keybind keyb)
    {
        var keybindEditor = new Control_Keybind
        {
            ContextKeybind = keyb,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        keybindEditor.KeybindUpdated += KeybindEditor_KeybindUpdated;

        var dp = new DockPanel
        {
            LastChildFill = true,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Tag = keybindEditor
        };

        var buttonRemoveKeybind = new Button
        {
            Content = "X",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Tag = dp
        };
        DockPanel.SetDock(buttonRemoveKeybind, Dock.Right);
        buttonRemoveKeybind.Click += ButtonRemoveKeybind_Click;


        var buttonEditKeybind = new Button
        {
            Content = "Edit",
            ToolTip = "Enter key names directly, including Windows-reserved shortcuts",
            VerticalAlignment = VerticalAlignment.Center,
            Tag = keybindEditor
        };
        DockPanel.SetDock(buttonEditKeybind, Dock.Right);
        buttonEditKeybind.Click += ButtonEditKeybind_Click;

        dp.Children.Add(buttonRemoveKeybind);
        dp.Children.Add(buttonEditKeybind);
        dp.Children.Add(keybindEditor);

        stackPanelShortcuts.Children.Add(dp);
    }

    private void ButtonEditKeybind_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Control_Keybind editor }) return;
        var input = new System.Windows.Controls.TextBox
        {
            Text = editor.ContextKeybind?.ToArray().Length > 0 ? editor.ContextKeybind.ToString() : "",
            Margin = new Thickness(0, 8, 0, 8)
        };
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var apply = new Button { Content = "Apply", IsDefault = true, MinWidth = 70, Margin = new Thickness(0, 8, 8, 0) };
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 70, Margin = new Thickness(0, 8, 0, 0) };
        var buttons = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
        buttons.Children.Add(apply);
        buttons.Children.Add(cancel);
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock
        {
            Text = "Enter key names in order, separated by +. Example: LControlKey + LMenu + Tab",
            TextWrapping = TextWrapping.Wrap
        });
        panel.Children.Add(input);
        panel.Children.Add(error);
        panel.Children.Add(buttons);
        var dialog = new Window
        {
            Title = "Edit shortcut",
            Width = 400,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            Owner = Window.GetWindow(this),
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = panel
        };
        apply.Click += (_, _) =>
        {
            if (!TryParseShortcut(input.Text, out var keys))
            {
                error.Text = "Use distinct, valid key names (for example LControlKey, LMenu, Tab).";
                return;
            }
            editor.ContextKeybind = new Keybind(keys);
            dialog.DialogResult = true;
        };
        dialog.Loaded += (_, _) => { input.Focus(); input.SelectAll(); };
        dialog.ShowDialog();
    }

    private static bool TryParseShortcut(string text, out Keys[] keys)
    {
        var parsed = new List<Keys>();
        foreach (var part in text.Split('+', StringSplitOptions.TrimEntries))
        {
            if (!Enum.GetNames<Keys>().Contains(part, StringComparer.OrdinalIgnoreCase) ||
                !Enum.TryParse<Keys>(part, true, out var key) ||
                (int)key is <= 0 or >= 255 || parsed.Contains(key))
            {
                keys = [];
                return false;
            }
            parsed.Add(key);
        }
        keys = parsed.ToArray();
        return keys.Length > 0;
    }

    private void AddStackPanelButton()
    {
        stackPanelShortcuts.Children.Add(_buttonAddNewShortcut);
    }

    private void KeybindEditor_KeybindUpdated(object? sender, Keybind newKeybind)
    {
        ApplySettings();
    }

    private void ApplySettings()
    {
        ((ShortcutAssistantLayerHandler)DataContext).Properties.ShortcutKeys = (
            from object child in stackPanelShortcuts.Children
            where (child as DockPanel)?.Tag is Control_Keybind
            select ((Control_Keybind) (child as DockPanel).Tag).ContextKeybind).ToArray();
    }

    private void comboboxPresentationType_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded && DataContext is ShortcutAssistantLayerHandler && sender is ComboBox comboBox)
            ((ShortcutAssistantLayerHandler)DataContext).Properties.PresentationType = (ShortcutAssistantPresentationType)comboBox.SelectedValue;
    }

    private void CreateDefaults()
    {
        _predefinedShortcuts.Add(
            new ShortcutNode("Windows") {
                Children =
                [
                    new ShortcutGroup("Ctrl")
                    {
                        Shortcuts =
                        [
                            new Keybind(new[] { Keys.LControlKey, Keys.X }),
                            new Keybind(new[] { Keys.LControlKey, Keys.C }),
                            new Keybind(new[] { Keys.LControlKey, Keys.V }),
                            new Keybind(new[] { Keys.LControlKey, Keys.Z }),
                            new Keybind(new[] { Keys.LControlKey, Keys.F4 }),
                            new Keybind(new[] { Keys.LControlKey, Keys.A }),
                            new Keybind(new[] { Keys.LControlKey, Keys.D }),
                            new Keybind(new[] { Keys.LControlKey, Keys.R }),
                            new Keybind(new[] { Keys.LControlKey, Keys.Y }),
                            new Keybind(new[] { Keys.LControlKey, Keys.Right }),
                            new Keybind(new[] { Keys.LControlKey, Keys.Left }),
                            new Keybind(new[] { Keys.LControlKey, Keys.Down }),
                            new Keybind(new[] { Keys.LControlKey, Keys.Up }),
                            new Keybind(new[] { Keys.LControlKey, Keys.LMenu, Keys.Tab }),
                            new Keybind(new[] { Keys.LControlKey, Keys.LMenu, Keys.LShiftKey, Keys.Tab }),
                            new Keybind(new[] { Keys.LControlKey, Keys.LShiftKey, Keys.Up }),
                            new Keybind(new[] { Keys.LControlKey, Keys.LShiftKey, Keys.Down }),
                            new Keybind(new[] { Keys.LControlKey, Keys.LShiftKey, Keys.Left }),
                            new Keybind(new[] { Keys.LControlKey, Keys.LShiftKey, Keys.Right }),
                            new Keybind(new[] { Keys.LControlKey, Keys.Escape }),
                            new Keybind(new[] { Keys.LControlKey, Keys.LShiftKey, Keys.Escape }),
                            new Keybind(new[] { Keys.LControlKey, Keys.Escape }),
                            new Keybind(new[] { Keys.LControlKey, Keys.F })
                        ]
                    },

                    new ShortcutGroup("Win")
                    {
                        Shortcuts =
                        [
                            new Keybind(new[] { Keys.LWin, Keys.L }),
                            new Keybind(new[] { Keys.LWin, Keys.D }),
                            new Keybind(new[] { Keys.LWin, Keys.B }),
                            new Keybind(new[] { Keys.LWin, Keys.A }),
                            new Keybind(new[] { Keys.LWin, Keys.LMenu, Keys.D }),
                            new Keybind(new[] { Keys.LWin, Keys.E }),
                            new Keybind(new[] { Keys.LWin, Keys.G }),
                            new Keybind(new[] { Keys.LWin, Keys.I }),
                            new Keybind(new[] { Keys.LWin, Keys.M }),
                            new Keybind(new[] { Keys.LWin, Keys.P }),
                            new Keybind(new[] { Keys.LWin, Keys.R }),
                            new Keybind(new[] { Keys.LWin, Keys.S }),
                            new Keybind(new[] { Keys.LWin, Keys.Up }),
                            new Keybind(new[] { Keys.LWin, Keys.Down }),
                            new Keybind(new[] { Keys.LWin, Keys.Left }),
                            new Keybind(new[] { Keys.LWin, Keys.Right }),
                            new Keybind(new[] { Keys.LWin, Keys.Home }),
                            new Keybind(new[] { Keys.LWin, Keys.D }),
                            new Keybind(new[] { Keys.LWin, Keys.LShiftKey, Keys.Left }),
                            new Keybind(new[] { Keys.LWin, Keys.LShiftKey, Keys.Up }),
                            new Keybind(new[] { Keys.LWin, Keys.LShiftKey, Keys.Right }),
                            new Keybind(new[] { Keys.LWin, Keys.LShiftKey, Keys.Down })
                        ]
                    },

                    new ShortcutGroup("Alt")
                    {
                        Shortcuts =
                        [
                            new Keybind(new[] { Keys.LMenu, Keys.Tab }),
                            new Keybind(new[] { Keys.LMenu, Keys.F4 }),
                            new Keybind(new[] { Keys.LMenu, Keys.Space }),
                            new Keybind(new[] { Keys.LMenu, Keys.Left }),
                            new Keybind(new[] { Keys.LMenu, Keys.Right }),
                            new Keybind(new[] { Keys.LMenu, Keys.PageUp }),
                            new Keybind(new[] { Keys.LMenu, Keys.PageDown }),
                            new Keybind(new[] { Keys.LMenu, Keys.Tab })
                        ]
                    }
                ]
            }
        );
    }
}