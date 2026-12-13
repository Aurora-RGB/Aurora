using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace AuroraTray;

internal static unsafe partial class Native
{
    internal const uint WmDestroy = 0x0002;
    internal const uint WmDrawItem = 0x002B;
    internal const uint WmMeasureItem = 0x002C;
    internal const uint WmContextMenu = 0x007B;
    internal const uint WmLeftDoubleClick = 0x0203;
    internal const uint WmApp = 0x8000;

    [StructLayout(LayoutKind.Sequential)]
    internal struct Point
    {
        internal int X, Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect
    {
        internal int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Message
    {
        internal nint Window;
        internal uint Id;
        internal nuint WParam;
        internal nint LParam;
        internal uint Time;
        internal Point Point;
        internal uint Private;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct WindowClass
    {
        internal uint Style;
        internal delegate* unmanaged[Stdcall]<nint, uint, nuint, nint, nint> Procedure;
        internal int ClassExtra, WindowExtra;
        internal nint Instance, Icon, Cursor, Background;
        internal char* MenuName, ClassName;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NotifyIconData
    {
        internal uint Size;
        internal nint Window;
        internal uint Id, Flags, CallbackMessage;
        internal nint Icon;
        internal fixed char Tip[128];
        internal uint State, StateMask;
        internal fixed char Info[256];
        internal uint Version;
        internal fixed char InfoTitle[64];
        internal uint InfoFlags;
        internal Guid Guid;
        internal nint BalloonIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MenuInfo
    {
        internal uint Size, Mask, Style, MaxHeight;
        internal nint Background;
        internal uint ContextHelpId;
        internal nuint Data;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MenuItemInfo
    {
        internal uint Size, Mask, Type, State, Id;
        internal nint Submenu, CheckedBitmap, UncheckedBitmap;
        internal nuint Data;
        internal char* Text;
        internal uint TextLength;
        internal nint ItemBitmap;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MeasureItem
    {
        internal uint ControlType, ControlId, ItemId, Width, Height;
        internal nuint Data;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DrawItem
    {
        internal uint ControlType, ControlId, ItemId, Action, State;
        internal nint ItemWindow, Dc;
        internal Rect Bounds;
        internal nuint Data;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct HighContrast
    {
        internal uint Size, Flags;
        internal nint Scheme;
    }

    [LibraryImport("kernel32", EntryPoint = "GetModuleHandleW")]
    internal static partial nint GetModuleHandle(nint name);

    [LibraryImport("user32", EntryPoint = "RegisterClassW")]
    internal static partial ushort RegisterClass(in WindowClass windowClass);

    [LibraryImport("user32", EntryPoint = "CreateWindowExW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial nint CreateWindowEx(uint exStyle, string className, string title, uint style,
        int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);

    [LibraryImport("user32", EntryPoint = "DefWindowProcW")]
    internal static partial nint DefWindowProc(nint window, uint message, nuint wParam, nint lParam);

    [LibraryImport("user32", EntryPoint = "GetMessageW")]
    internal static partial int GetMessage(out Message message, nint window, uint min, uint max);

    [LibraryImport("user32")]
    internal static partial int TranslateMessage(in Message message);

    [LibraryImport("user32", EntryPoint = "DispatchMessageW")]
    internal static partial nint DispatchMessage(in Message message);

    [LibraryImport("user32", EntryPoint = "PostMessageW")]
    internal static partial int PostMessage(nint window, uint message, nuint wParam, nint lParam);

    [LibraryImport("user32", EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial nint FindWindow(string className, string title);

    [LibraryImport("user32", EntryPoint = "SendMessageTimeoutW")]
    internal static partial nint SendMessageTimeout(nint window, uint message, nuint wParam, nint lParam,
        uint flags, uint timeout, out nuint result);

    [LibraryImport("user32")]
    internal static partial int DestroyWindow(nint window);

    [LibraryImport("user32")]
    internal static partial void PostQuitMessage(int exitCode);

    [LibraryImport("user32", EntryPoint = "RegisterWindowMessageW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial uint RegisterWindowMessage(string message);

    [LibraryImport("user32")]
    internal static partial int ChangeWindowMessageFilterEx(nint window, uint message, uint action, nint filter);

    [LibraryImport("user32")]
    internal static partial int DestroyIcon(nint icon);

    [LibraryImport("shell32", EntryPoint = "ExtractIconExW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial uint ExtractIconEx(string file, int index, nint* large, out nint small, uint count);

    [LibraryImport("shell32", EntryPoint = "Shell_NotifyIconW")]
    internal static partial int ShellNotifyIcon(uint message, in NotifyIconData data);

    [LibraryImport("user32")]
    internal static partial nint CreatePopupMenu();

    [LibraryImport("user32", EntryPoint = "InsertMenuItemW")]
    internal static partial int InsertMenuItem(nint menu, uint position, int byPosition, in MenuItemInfo item);

    [LibraryImport("user32")]
    internal static partial int SetMenuInfo(nint menu, in MenuInfo info);

    [LibraryImport("user32")]
    internal static partial int DestroyMenu(nint menu);

    [LibraryImport("user32")]
    internal static partial uint TrackPopupMenu(nint menu, uint flags, int x, int y, int reserved, nint window, nint rect);

    [LibraryImport("user32")]
    internal static partial int SetForegroundWindow(nint window);

    [LibraryImport("user32")]
    internal static partial int AllowSetForegroundWindow(uint processId);

    [LibraryImport("user32")]
    internal static partial int GetCursorPos(out Point point);

    [LibraryImport("user32")]
    internal static partial int SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);

    [LibraryImport("user32")]
    internal static partial uint GetDpiForWindow(nint window);

    [LibraryImport("user32", EntryPoint = "SystemParametersInfoW")]
    internal static partial int SystemParametersInfo(uint action, uint param, ref HighContrast data, uint flags);

    [LibraryImport("gdi32")]
    internal static partial nint CreateSolidBrush(uint color);

    [LibraryImport("gdi32", EntryPoint = "CreateFontW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial nint CreateFont(int height, int width, int escapement, int orientation, int weight,
        uint italic, uint underline, uint strikeout, uint charSet, uint outputPrecision, uint clipPrecision,
        uint quality, uint pitchAndFamily, string face);

    [LibraryImport("gdi32")]
    internal static partial int DeleteObject(nint handle);

    [LibraryImport("gdi32")]
    internal static partial nint SelectObject(nint dc, nint handle);

    [LibraryImport("gdi32")]
    internal static partial uint SetTextColor(nint dc, uint color);

    [LibraryImport("gdi32")]
    internal static partial int SetBkMode(nint dc, int mode);

    [LibraryImport("user32")]
    internal static partial int FillRect(nint dc, in Rect rect, nint brush);

    [LibraryImport("user32", EntryPoint = "DrawTextW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial int DrawText(nint dc, string text, int length, ref Rect rect, uint format);

    [LibraryImport("kernel32", EntryPoint = "WaitNamedPipeW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial int WaitNamedPipe(string path, uint timeout);

    [LibraryImport("kernel32")]
    internal static partial SafeFileHandle CreateToolhelp32Snapshot(uint flags, uint pid);

    [LibraryImport("kernel32", EntryPoint = "Process32FirstW")]
    internal static partial int Process32First(SafeFileHandle snapshot, ref ProcessEntry entry);

    [LibraryImport("kernel32", EntryPoint = "Process32NextW")]
    internal static partial int Process32Next(SafeFileHandle snapshot, ref ProcessEntry entry);

    [LibraryImport("kernel32")]
    internal static partial int ProcessIdToSessionId(uint processId, out uint sessionId);

    [StructLayout(LayoutKind.Sequential)]
    internal struct ProcessEntry
    {
        internal uint Size, Usage, Id;
        internal nuint DefaultHeap;
        internal uint ModuleId, Threads, ParentId;
        internal int Priority;
        internal uint Flags;
        internal fixed char ExeFile[260];
    }
}
