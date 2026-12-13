using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Aurora.Ipc;
using AuroraRgb.Devices;

namespace AuroraRgb;

public sealed class AuroraControlInterface(AuroraApp auroraApp)
{
    public DeviceManager? DeviceManager { private get; set; }

    public async void ShowErrorNotification(string message)
    {
        try
        {
            await PipeClient.SendAsync(TrayIntegration.NotificationPipe,
                message.Replace('\r', ' ').Replace('\n', ' '), 500).ConfigureAwait(false);
        }
        catch (Exception e) when (e is IOException or TimeoutException or OperationCanceledException or UnauthorizedAccessException)
        {
            Global.logger.Debug(e, "Could not notify the Aurora tray");
        }
    }

    public void OnAuroraCommandReceived(object? sender, string e)
    {
        switch (e)
        {
            case AuroraProtocol.RestartAurora:
                RestartAurora();
                break;
            case AuroraProtocol.RestartAll:
                ShutdownDevices().Wait();
                RestartAurora();
                break;
            case AuroraProtocol.QuitAll:
                ShutdownDevices().Wait();
                ExitApp();
                break;
            case AuroraProtocol.QuitAurora:
                ExitApp();
                break;
            case AuroraProtocol.RestartDevices:
                RestartDevices().Wait();
                break;
            case AuroraProtocol.QuitDevices:
                ShutdownDevices().Wait();
                break;
            case AuroraProtocol.StartDevices:
                if (DeviceManager == null)
                {
                    return;
                }
                DeviceManager.InitializeDevices().Wait();
                break;
            case AuroraProtocol.Restore:
                ShowWindow();
                break;
        }
    }

    public void ShowWindow()
    {
        auroraApp.DisplayWindow();
    }

    public void ExitApp()
    {
        //to only shutdown Aurora itself
        DeviceManager?.Detach();
        if (Thread.CurrentThread == Application.Current.Dispatcher.Thread)
        {
            Application.Current.Shutdown();
        }
        else
        {
            Application.Current.Dispatcher.BeginInvoke(() =>
            {
                Application.Current.Shutdown();
            });
        }
    }

    public async Task RestartDevices()
    {
        if (DeviceManager == null)
        {
            return;
        }
        await DeviceManager.ResetDevices();
    }

    public async Task ShutdownDevices()
    {
        if (DeviceManager == null)
        {
            return;
        }
        await DeviceManager.ShutdownDevices();
    }

    public void RestartAurora()
    {
        //so that we don't restart device manager
        DeviceManager?.Detach();

        Application.Current.Dispatcher.BeginInvoke(RestartAuroraApplicationCall);
    }

    private void RestartAuroraApplicationCall()
    {
        var auroraPath = Path.Combine(Global.ExecutingDirectory, Global.AuroraExe);

        var currentProcess = Environment.ProcessId;
        var minimizedArg = Application.Current?.MainWindow?.Visibility == Visibility.Visible ? "" : " -minimized";
        Process.Start(new ProcessStartInfo
        {
            FileName = auroraPath,
            Arguments = $"-restart {currentProcess}{minimizedArg}"
        });

        ExitApp();
    }
}
