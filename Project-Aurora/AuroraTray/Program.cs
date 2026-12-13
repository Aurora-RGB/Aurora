using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using Aurora.Ipc;

namespace AuroraTray;

internal sealed class Program
{
    private const string WindowClass = "AuroraRgb.Tray";
    private const string WindowTitle = "Aurora RGB";
    private const uint TrayEvent = Native.WmApp + 1;
    private const uint ComponentStarted = Native.WmApp + 2;
    private const uint NotificationReceived = Native.WmApp + 3;
    private const uint ComponentExited = Native.WmApp + 4;
    private const uint AddIcon = 0, ModifyIcon = 1, DeleteIcon = 2, FocusIcon = 3, SetIconVersion = 4;
    private const uint ShowTooltip = 0x84;

    private static Program? _instance;
    private readonly ConcurrentQueue<string> _notifications = new();
    private AuroraProcesses _processes;
    private Process? _auroraProcess, _deviceProcess;
    private TrayMenu? _menu;
    private uint _taskbarCreated;
    private nint _window, _icon;
    private bool _iconRegistered;

    private static int Main()
    {
        try
        {
            using var mutex = new Mutex(true, TrayIntegration.MutexName, out var firstInstance);
            if (!firstInstance)
            {
                var existing = Native.FindWindow(WindowClass, WindowTitle);
                const uint flags = 0x02 | 0x20; // SMTO_ABORTIFHUNG | SMTO_ERRORONEXIT
                if (existing != 0 && Native.SendMessageTimeout(existing, ComponentStarted, 0, 0,
                        flags, 1000, out var result) != 0 && result != 0)
                {
                    return 0;
                }

                // The previous tray may be shutting down as a component starts.
                try
                {
                    if (!mutex.WaitOne(1000))
                    {
                        return 0;
                    }
                }
                catch (AbandonedMutexException)
                {
                    // This instance took ownership after the prior instance exited.
                }
            }

            try
            {
                return new Program().Run();
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }
        catch (UnauthorizedAccessException)
        {
            return 1;
        }
    }

    private unsafe int Run()
    {
        _instance = this;
        _taskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");
        var module = Native.GetModuleHandle(0);
        fixed (char* name = WindowClass)
        {
            if (Native.RegisterClass(new Native.WindowClass
                {
                    ClassName = name,
                    Instance = module,
                    Procedure = &WindowProcedure,
                }) == 0)
            {
                return 1;
            }
        }

        _window = Native.CreateWindowEx(0x80, WindowClass, WindowTitle, 0x80000000,
            0, 0, 0, 0, 0, 0, module, 0); // hidden top-level tool window
        if (_window == 0)
        {
            return 1;
        }

        Native.ChangeWindowMessageFilterEx(_window, _taskbarCreated, 1, 0);
        Native.ChangeWindowMessageFilterEx(_window, TrayEvent, 1, 0);
        Native.ChangeWindowMessageFilterEx(_window, ComponentStarted, 1, 0);
        if (!RefreshProcesses())
        {
            Native.DestroyWindow(_window);
            return 0;
        }

        Native.ExtractIconEx(Environment.ProcessPath!, 0, null, out _icon, 1);
        RegisterIcon();

        using var stop = new CancellationTokenSource();
        _ = ListenForNotifications(stop.Token);
        int result;
        while ((result = Native.GetMessage(out var message, 0, 0, 0)) > 0)
        {
            Native.TranslateMessage(message);
            Native.DispatchMessage(message);
        }

        stop.Cancel();
        _auroraProcess?.Dispose();
        _deviceProcess?.Dispose();
        Native.ShellNotifyIcon(DeleteIcon, IconData());
        Native.DestroyIcon(_icon);
        return result < 0 ? 1 : 0;
    }

    private bool RefreshProcesses()
    {
        if (AuroraProcesses.Find() is { } processes)
        {
            _processes = processes;
            WatchProcess(ref _auroraProcess, processes.Aurora);
            WatchProcess(ref _deviceProcess, processes.Devices);
        }
        return _processes.AnyRunning;
    }

    private void WatchProcess(ref Process? current, uint pid)
    {
        if ((current?.Id ?? 0) == pid)
        {
            return;
        }
        current?.Dispose();
        current = null;
        if (pid == 0)
        {
            return;
        }

        Process? process = null;
        try
        {
            process = Process.GetProcessById((int)pid);
            process.Exited += OnProcessExited;
            process.EnableRaisingEvents = true;
            current = process;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or Win32Exception { NativeErrorCode: 87 })
        {
            // The component exited between the snapshot and opening its process handle.
            OnProcessExited(null, EventArgs.Empty);
        }
        catch (Win32Exception e)
        {
            Debug.WriteLine(e);
        }
        finally
        {
            if (current == null)
            {
                process?.Dispose();
            }
        }
    }

    private void OnProcessExited(object? sender, EventArgs e) => Native.PostMessage(_window, ComponentExited, 0, 0);

    private async Task ListenForNotifications(CancellationToken stop)
    {
        await using var pipe = new NamedPipeServerStream(TrayIntegration.NotificationPipe, PipeDirection.In, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        while (!stop.IsCancellationRequested)
        {
            var connected = false;
            try
            {
                await pipe.WaitForConnectionAsync(stop);
                connected = true;
                using var reader = new StreamReader(pipe, leaveOpen: true);
                if (await reader.ReadLineAsync(stop) is { Length: > 0 } message)
                {
                    Notify(message);
                }
            }
            catch (IOException e)
            {
                Debug.WriteLine(e);
            }
            finally
            {
                if (connected)
                {
                    pipe.Disconnect();
                }
            }
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvStdcall)])]
    private static nint WindowProcedure(nint window, uint message, nuint wParam, nint lParam)
    {
        try
        {
            return _instance!.HandleMessage(window, message, wParam, lParam);
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
            return Native.DefWindowProc(window, message, wParam, lParam);
        }
    }

    private unsafe nint HandleMessage(nint window, uint message, nuint wParam, nint lParam)
    {
        switch (message)
        {
            case TrayEvent:
                switch ((uint)(ushort)lParam)
                {
                    case Native.WmContextMenu:
                        ShowMenu(unchecked((short)wParam), unchecked((short)(wParam >> 16)));
                        break;
                    case Native.WmLeftDoubleClick:
                    case 0x401: // NIN_KEYSELECT
                        Native.SetForegroundWindow(window);
                        Dispatch(TrayAction.OpenAurora, _processes.ReadStatus());
                        break;
                }
                return 0;
            case Native.WmDrawItem when _menu != null && wParam == 0:
                _menu.Draw((Native.DrawItem*)lParam);
                return 1;
            case Native.WmMeasureItem when _menu != null && wParam == 0:
                _menu.Measure((Native.MeasureItem*)lParam);
                return 1;
            case ComponentStarted:
            case ComponentExited:
                if (!RefreshProcesses())
                {
                    Native.DestroyWindow(window);
                    return 0;
                }
                if (_iconRegistered)
                {
                    UpdateTooltip(ModifyIcon);
                }
                else
                {
                    RegisterIcon();
                }
                return 1;
            case NotificationReceived:
                while (_notifications.TryDequeue(out var notification))
                {
                    ShowNotification(notification);
                }
                return 0;
            case Native.WmDestroy:
                Native.PostQuitMessage(0);
                return 0;
            default:
                if (message == _taskbarCreated && _taskbarCreated != 0)
                {
                    RegisterIcon();
                    return 0;
                }
                break;
        }
        return Native.DefWindowProc(window, message, wParam, lParam);
    }

    private void ShowMenu(int x, int y)
    {
        if (_menu != null)
        {
            return;
        }
        if (x == -1 && y == -1 && Native.GetCursorPos(out var cursor) != 0)
        {
            (x, y) = (cursor.X, cursor.Y);
        }

        Native.SetWindowPos(_window, 0, x, y, 0, 0, 0x15); // keep size and z-order, no activation
        Native.SetForegroundWindow(_window);
        using var menu = new TrayMenu(_processes.ReadStatus(), MenuTheme.Read(), Native.GetDpiForWindow(_window));
        _menu = menu;
        TrayAction action;
        try
        {
            action = menu.Show(_window, x, y);
        }
        finally
        {
            _menu = null;
            Native.PostMessage(_window, 0, 0, 0);
        }
        if (action != TrayAction.OpenAurora)
        {
            Native.ShellNotifyIcon(FocusIcon, IconData());
        }
        if (action != TrayAction.None)
        {
            Dispatch(action, _processes.ReadStatus());
        }
    }

    private void Dispatch(TrayAction action, AuroraStatus status)
    {
        if (action == TrayAction.OpenAurora && status.Aurora.Running)
        {
            Native.AllowSetForegroundWindow(status.Aurora.ProcessId);
        }
        _ = Task.Run(async () =>
        {
            try
            {
                await RunAction(action, status);
            }
            catch (Exception e) when (e is IOException or TimeoutException or OperationCanceledException
                                       or UnauthorizedAccessException or Win32Exception)
            {
                if (e is not Win32Exception { NativeErrorCode: 1223 }) // user cancelled elevation
                {
                    Notify("Aurora could not complete the command. Check the tray status and try again.");
                }
            }
        });
    }

    private static Task RunAction(TrayAction action, AuroraStatus status)
    {
        if (action == TrayAction.OpenAurora && !status.Aurora.Running)
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = Path.Combine(AppContext.BaseDirectory, AuroraProtocol.AuroraProcess + ".exe"),
                WorkingDirectory = AppContext.BaseDirectory,
                UseShellExecute = true,
            });
            return Task.CompletedTask;
        }

        if (!status.Aurora.PipeReady && action is TrayAction.RestartDevices or TrayAction.QuitDevices)
        {
            var message = action == TrayAction.RestartDevices
                ? AuroraProtocol.ReloadControllers
                : AuroraProtocol.QuitDeviceManager;
            return PipeClient.SendAsync(AuroraProtocol.DevicesPipe, message);
        }

        var command = action switch
        {
            TrayAction.OpenAurora => AuroraProtocol.Restore,
            TrayAction.RestartAurora => AuroraProtocol.RestartAurora,
            TrayAction.StartDevices => AuroraProtocol.StartDevices,
            TrayAction.RestartDevices => AuroraProtocol.RestartDevices,
            TrayAction.QuitAurora => AuroraProtocol.QuitAurora,
            TrayAction.QuitDevices => AuroraProtocol.QuitDevices,
            TrayAction.QuitAll => AuroraProtocol.QuitAll,
            _ => throw new ArgumentOutOfRangeException(nameof(action)),
        };
        return PipeClient.SendAsync(AuroraProtocol.AuroraPipe, command);
    }

    private unsafe Native.NotifyIconData IconData() => new()
    {
        Size = (uint)sizeof(Native.NotifyIconData),
        Window = _window,
        Id = 1,
    };

    private void RegisterIcon()
    {
        _iconRegistered = UpdateTooltip(AddIcon);
        if (_iconRegistered)
        {
            var data = IconData();
            data.Version = 4;
            Native.ShellNotifyIcon(SetIconVersion, data);
        }
    }

    private unsafe bool UpdateTooltip(uint action)
    {
        var data = IconData();
        data.Flags = ShowTooltip;
        if (action == AddIcon)
        {
            data.Flags |= 0x1 | 0x2; // NIF_MESSAGE | NIF_ICON
            data.CallbackMessage = TrayEvent;
            data.Icon = _icon;
        }
        var aurora = _processes.Aurora != 0 ? "Running" : "Stopped";
        var devices = _processes.Devices != 0 ? "Running" : "Stopped";
        var tip = $"Aurora RGB\nAurora: {aurora}\nDevice Manager: {devices}";
        tip.AsSpan().CopyTo(new Span<char>(data.Tip, 127));
        return Native.ShellNotifyIcon(action, data) != 0;
    }

    private void Notify(string message)
    {
        _notifications.Enqueue(message);
        Native.PostMessage(_window, NotificationReceived, 0, 0);
    }

    private unsafe void ShowNotification(string message)
    {
        var data = IconData();
        data.Flags = 0x10; // NIF_INFO
        data.InfoFlags = 3; // NIIF_ERROR
        "Aurora RGB".AsSpan().CopyTo(new Span<char>(data.InfoTitle, 63));
        message.AsSpan(0, Math.Min(message.Length, 255)).CopyTo(new Span<char>(data.Info, 255));
        Native.ShellNotifyIcon(ModifyIcon, data);
    }
}
