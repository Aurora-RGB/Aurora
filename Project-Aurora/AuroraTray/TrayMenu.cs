using Microsoft.Win32;

namespace AuroraTray;

internal enum TrayAction
{
    None,
    OpenAurora,
    RestartAurora,
    StartDevices,
    RestartDevices,
    QuitAurora,
    QuitDevices,
    QuitAll,
}

internal readonly record struct MenuTheme(bool Dark, bool HighContrast)
{
    internal static unsafe MenuTheme Read()
    {
        var contrast = new Native.HighContrast { Size = (uint)sizeof(Native.HighContrast) };
        Native.SystemParametersInfo(0x0042, contrast.Size, ref contrast, 0); // SPI_GETHIGHCONTRAST
        using var personalize = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return new MenuTheme(personalize?.GetValue("AppsUseLightTheme") is 0, (contrast.Flags & 1) != 0);
    }
}

internal sealed unsafe class TrayMenu : IDisposable
{
    private const uint CenteredLine = 0x04 | 0x20 | 0x800; // DT_VCENTER | DT_SINGLELINE | DT_NOPREFIX

    private readonly record struct Row(string? Text, TrayAction Action = TrayAction.None, bool Enabled = false,
        ComponentStatus? Status = null);

    private readonly Row[] _rows;
    private readonly MenuTheme _theme;
    private readonly nint _menu, _background, _selected, _font;
    private readonly uint _dpi;

    internal TrayMenu(AuroraStatus status, MenuTheme theme, uint dpi)
    {
        _theme = theme;
        _dpi = dpi == 0 ? 96 : dpi;
        var (aurora, devices) = status;
        _rows =
        [
            new("Aurora", Status: aurora),
            new("Device Manager", Status: devices),
            new(null),
            new("Open Aurora", TrayAction.OpenAurora, !aurora.Running || aurora.PipeReady),
            new("Restart Aurora", TrayAction.RestartAurora, aurora.PipeReady),
            devices.Running
                ? new("Restart Devices", TrayAction.RestartDevices, aurora.PipeReady || devices.PipeReady)
                : new("Start Devices", TrayAction.StartDevices, aurora.PipeReady),
            new(null),
            new("Quit Aurora", TrayAction.QuitAurora, aurora.PipeReady),
            new("Quit Devices", TrayAction.QuitDevices, devices.Running && (aurora.PipeReady || devices.PipeReady)),
            new("Quit All", TrayAction.QuitAll, aurora.PipeReady && devices.Running),
        ];

        _menu = Native.CreatePopupMenu();
        if (!theme.HighContrast)
        {
            _background = Native.CreateSolidBrush(theme.Dark ? 0x181818u : 0xFAFAFAu);
            _selected = Native.CreateSolidBrush(theme.Dark ? 0x383838u : 0xE5E5E5u);
            _font = Native.CreateFont(-Scale(13), 0, 0, 0, 400, 0, 0, 0, 1, 0, 0, 5, 0, "Segoe UI");
            Native.SetMenuInfo(_menu, new Native.MenuInfo
            {
                Size = (uint)sizeof(Native.MenuInfo),
                Mask = 0x2, // MIM_BACKGROUND
                Background = _background,
            });
        }

        for (var index = 0; index < _rows.Length; index++)
        {
            var row = _rows[index];
            var separator = row.Text == null;
            var menuText = row.Text;
            if (row.Status is { } component)
            {
                menuText = theme.HighContrast
                    ? $"{row.Text}   {StatusCircle(component)}"
                    : $"{row.Text}, {component.Description}";
            }
            fixed (char* label = menuText)
            {
                Native.InsertMenuItem(_menu, (uint)index, 1, new Native.MenuItemInfo
                {
                    Size = (uint)sizeof(Native.MenuItemInfo),
                    Mask = 0x1 | 0x2 | 0x20 | 0x40 | 0x100, // state, ID, data, string, type
                    Type = separator ? 0x800u : theme.HighContrast ? 0u : 0x100u,
                    State = row.Enabled ? 0u : 3u,
                    Id = (uint)index + 1,
                    Data = (nuint)index,
                    Text = label,
                });
            }
        }
    }

    internal TrayAction Show(nint window, int x, int y)
    {
        const uint flags = 0x0002 | 0x0020 | 0x0100 | 0x4000; // right button, bottom, return command, no animation
        var selected = Native.TrackPopupMenu(_menu, flags, x, y, 0, window, 0);
        return selected == 0 ? TrayAction.None : _rows[selected - 1].Action;
    }

    internal void Measure(Native.MeasureItem* item)
    {
        item->Width = (uint)Scale(184);
        item->Height = (uint)Scale(28);
    }

    internal void Draw(Native.DrawItem* item)
    {
        var row = _rows[(int)item->Data];
        var selected = row.Enabled && (item->State & 1) != 0;
        var rect = item->Bounds;
        Native.FillRect(item->Dc, rect, selected ? _selected : _background);
        var previousFont = Native.SelectObject(item->Dc, _font);
        Native.SetBkMode(item->Dc, 1); // TRANSPARENT
        var readable = row.Enabled || row.Status.HasValue;
        Native.SetTextColor(item->Dc, _theme.Dark
            ? readable ? 0xFFFFFFu : 0xB8B8B8u
            : readable ? 0x171717u : 0x575757u);
        rect.Left += Scale(15);
        rect.Right -= Scale(12);
        Native.DrawText(item->Dc, row.Text ?? "", -1, ref rect, CenteredLine | 0x8000);
        if (row.Status is { } component)
        {
            Native.SetTextColor(item->Dc, StatusColor(component));
            Native.DrawText(item->Dc, StatusCircle(component), -1, ref rect, CenteredLine | 0x02);
        }
        Native.SelectObject(item->Dc, previousFont);
    }

    private static string StatusCircle(ComponentStatus status) =>
        !status.Running ? "○" : status.PipeReady ? "●" : "◐";

    // GDI colors use COLORREF byte order (blue, green, red).
    private uint StatusColor(ComponentStatus status)
    {
        if (!status.Running)
            return _theme.Dark ? 0x7373FFu : 0x362FB7u;
        if (status.PipeReady)
            return _theme.Dark ? 0x8AD65Bu : 0x437816u;
        return _theme.Dark ? 0x52BEF5u : 0x005E97u;
    }

    private int Scale(int value) => (int)((value * _dpi + 48) / 96);

    public void Dispose()
    {
        Native.DestroyMenu(_menu);
        Native.DeleteObject(_background);
        Native.DeleteObject(_selected);
        Native.DeleteObject(_font);
    }
}
