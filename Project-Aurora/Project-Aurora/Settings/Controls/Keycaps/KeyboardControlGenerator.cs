using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AuroraRgb.Modules.Layouts;
using AuroraRgb.Settings.Layouts;
using AuroraRgb.Utils;
using Common.Devices;

namespace AuroraRgb.Settings.Controls.Keycaps;

internal static class KeyboardControlGenerator
{
    internal static Grid Generate(KeyboardLayoutGeometry layout, string imagesPath,
        bool abstractKeycaps, Dictionary<DeviceKeys, Keycap>? keycaps = null)
    {
        var keyboard = new Grid { Width = layout.Grid.GridWidth, Height = layout.Grid.GridHeight };
        if (layout.Keys.Length == 0)
        {
            DisplayNoKeyboardError(keyboard);
            return keyboard;
        }

        var keyLights = Global.effengine?.GetKeyboardLights();
        foreach (var (key, x, y) in layout.Keys)
        {
            var keycap = CreateKey(key, imagesPath, abstractKeycaps);
            keycap.Margin = new Thickness(x, y, 0, 0);

            if (keyLights != null && keyLights.TryGetValue(key.Tag, out var keyColor))
            {
                var opaqueColor = ColorUtils.MultiplyColorByScalar(keyColor, keyColor.A / 255.0D);
                keycap.SetColor(Color.FromArgb(255, opaqueColor.R, opaqueColor.G, opaqueColor.B));
            }

            keyboard.Children.Add(keycap);
            if (key.Tag != DeviceKeys.NONE)
                keycaps?.TryAdd(key.Tag, keycap);
        }

        return keyboard;
    }

    private static void DisplayNoKeyboardError(Panel keyboard)
    {
        var errorMessage = new Label();
        var infoPanel = new DockPanel();
        var infoMessage = new TextBlock
        {
            Text = "No keyboard selected\r\nPlease select your keyboard in the settings",
            TextAlignment = TextAlignment.Center,
            Foreground = new SolidColorBrush(Color.FromArgb(255, 255, 0, 0)),
        };

        DockPanel.SetDock(infoMessage, Dock.Top);
        infoPanel.Children.Add(infoMessage);

        var infoInstruction = new DockPanel();

        infoInstruction.Children.Add(new TextBlock
        {
            Text = "Press (",
            Foreground = new SolidColorBrush(Color.FromArgb(255, 255, 0, 0)),
            VerticalAlignment = VerticalAlignment.Center
        });

        infoInstruction.Children.Add(new Image
        {
            Source = new BitmapImage(new Uri(@"Resources/settings_icon.png", UriKind.Relative)),
            Stretch = Stretch.Uniform,
            Height = 40.0,
            VerticalAlignment = VerticalAlignment.Center
        });

        infoInstruction.Children.Add(new TextBlock
        {
            Text = ") and go into \"Devices & Integrations\" tab",
            Foreground = new SolidColorBrush(Color.FromArgb(255, 255, 0, 0)),
            VerticalAlignment = VerticalAlignment.Center
        });

        DockPanel.SetDock(infoInstruction, Dock.Bottom);
        infoPanel.Children.Add(infoInstruction);

        errorMessage.Content = infoPanel;

        errorMessage.FontSize = 16.0;
        errorMessage.FontWeight = FontWeights.Bold;
        errorMessage.HorizontalContentAlignment = HorizontalAlignment.Center;
        errorMessage.VerticalContentAlignment = VerticalAlignment.Center;

        keyboard.Children.Add(errorMessage);
    }

    private static Keycap CreateKey(KeyboardKey key, string imagesPath, bool abstractKeycaps)
    {
        var imagePath = !string.IsNullOrWhiteSpace(key.Image) ? Path.Combine(imagesPath, key.Image) : "";

        if (abstractKeycaps)
            return new Control_GhostKeycap(key, imagePath);

        return Global.Configuration.VirtualkeyboardKeycapType switch
        {
            KeycapType.Default_backglow => new Control_DefaultKeycapBackglow(key, imagePath),
            KeycapType.Default_backglow_only => new Control_DefaultKeycapBackglowOnly(key, imagePath),
            KeycapType.Colorized => new Control_ColorizedKeycap(key, imagePath),
            KeycapType.Colorized_blank => new Control_ColorizedKeycapBlank(key, imagePath),
            _ => new Control_DefaultKeycap(key, imagePath)
        };
    }
}
