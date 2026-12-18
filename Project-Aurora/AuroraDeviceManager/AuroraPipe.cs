using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using Aurora.Ipc;
using AuroraDeviceManager.Devices;
using AuroraDeviceManager.Utils;
using Common;
using Common.Devices;
using RGB.NET.Core;

namespace AuroraDeviceManager;

public sealed class AuroraPipe : IDisposable
{
    public event EventHandler<EventArgs>? Shutdown;

    private readonly DeviceManager _deviceManager;

    private readonly List<NamedPipeServerStream> _pipes = [];
    private readonly SemaphoreSlim _restartLock = new(1, 1);
    private readonly CancellationTokenSource _stopping = new();

    public AuroraPipe(DeviceManager deviceManager)
    {
        _deviceManager = deviceManager;

        _ = AcceptConnections(_stopping.Token);
    }

    private async Task AcceptConnections(CancellationToken cancellationToken)
    {
        var securityIdentifier = new SecurityIdentifier(WellKnownSidType.WorldSid, null);

        var pipeSecurity = new PipeSecurity();
        pipeSecurity.AddAccessRule(new PipeAccessRule(securityIdentifier,
            PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance | PipeAccessRights.FullControl,
            AccessControlType.Allow));

        while (!cancellationToken.IsCancellationRequested)
        {
            NamedPipeServerStream? pipe = null;
            try
            {
                lock (_pipes)
                {
                    if (cancellationToken.IsCancellationRequested)
                        return;

                    pipe = NamedPipeServerStreamAcl.Create(Constants.DeviceManagerPipe, PipeDirection.In,
                        NamedPipeServerStream.MaxAllowedServerInstances, PipeTransmissionMode.Message,
                        PipeOptions.Asynchronous, 5 * 1024, 5 * 1024, pipeSecurity);
                    _pipes.Add(pipe);
                }

                await pipe.WaitForConnectionAsync(cancellationToken);
                _ = ReceiveConnection(pipe);
            }
            catch (Exception e)
            {
                if (pipe != null)
                    ClosePipe(pipe);

                if (!cancellationToken.IsCancellationRequested)
                {
                    Global.Logger.Warning(e, "Device Manager pipe accept failed");
                    await Task.Delay(50, CancellationToken.None);
                }
            }
        }
    }

    private async Task ReceiveConnection(NamedPipeServerStream pipe)
    {
        try
        {
            await ReceiveCommands(pipe);
        }
        catch (Exception e)
        {
            if (!_stopping.IsCancellationRequested)
                Global.Logger.Warning(e, "Device Manager pipe connection failed");
        }
        finally
        {
            ClosePipe(pipe);
        }
    }

    private void ClosePipe(NamedPipeServerStream pipe)
    {
        lock (_pipes)
        {
            if (_pipes.Remove(pipe))
                pipe.Dispose();
        }
    }

    private async Task ReceiveCommands(NamedPipeServerStream pipe)
    {
        using var sr = new StreamReader(pipe, leaveOpen: true);
        while (pipe.IsConnected && await sr.ReadLineAsync() is { } command)
        {
            using var splits = command.Split(Constants.StringSplit).AsEnumerable().GetEnumerator();

            var word = splits.Next();
            Global.Logger.Information("Received pipe command: {Word}", word);
            switch (word)
            {
                case DeviceCommands.Quit:
                    Global.Logger.Information("Received close command");
                    Shutdown?.Invoke(this, EventArgs.Empty);
                    return;
                case AuroraProtocol.ReloadControllers:
                    if (await _restartLock.WaitAsync(0))
                    {
                        try
                        {
                            await _deviceManager.ShutdownDevices();
                            if (!App.Closing)
                            {
                                await _deviceManager.InitializeDevices();
                            }
                        }
                        finally
                        {
                            _restartLock.Release();
                        }
                    }
                    break;
                case DeviceCommands.Enable:
                {
                    var deviceController = splits.Next();
                    await _deviceManager.Enable(deviceController);
                    break;
                }
                case DeviceCommands.Disable:
                {
                    var deviceController = splits.Next();
                    await _deviceManager.Disable(deviceController);
                    break;
                }
                case DeviceCommands.EnableDevice:
                {
                    var deviceId = splits.Next();
                    await _deviceManager.EnableDevice(deviceId);
                    break;
                }
                case DeviceCommands.DisableDevice:
                {
                    var deviceId = splits.Next();
                    await _deviceManager.DisableDevice(deviceId);
                    break;
                }
                case DeviceCommands.Blink:
                {
                    var deviceId = splits.Next();
                    var deviceLed = (LedId)int.Parse(splits.Next());
                    await _deviceManager.BlinkDevice(deviceId, deviceLed);
                    break;
                }
                case DeviceCommands.Remap:
                {
                    var deviceId = splits.Next();
                    var deviceLed = (LedId)int.Parse(splits.Next());
                    var remappedKey = (DeviceKeys)int.Parse(splits.Next());
                    _deviceManager.RemapKey(deviceId, deviceLed, remappedKey);
                    break;
                }
                case DeviceCommands.Unmap:
                {
                    var deviceId = splits.Next();
                    var deviceLed = (LedId)int.Parse(splits.Next());
                    _deviceManager.RemapKey(deviceId, deviceLed, null);
                    break;
                }
                case DeviceCommands.Share:
                {
                    await _deviceManager.ShareRemappableDevices();
                    break;
                }
                case DeviceCommands.Recalibrate:
                {
                    var deviceId = splits.Next();
                    var calibration = JsonSerializer.Deserialize(splits.Next(), SourceGenerationContext.Default.DeviceCalibration)
                                      ?? DeviceCalibration.Identity;

                    Global.DeviceConfig.DeviceColorCalibrations[deviceId] = calibration;
                    break;
                }
                case DeviceCommands.CalibrationPreview:
                {
                    var deviceId = splits.Next();
                    var color = SimpleColor.FromArgb(int.Parse(splits.Next()));
                    _deviceManager.PreviewDeviceColor(deviceId, color);
                    break;
                }
                case DeviceCommands.CalibrationEnd:
                {
                    _deviceManager.EndCalibration();
                    break;
                }
                default:
                {
                    Global.Logger.Warning("Unknown command: {Command}", command);
                    break;
                }
            }
        }
    }

    public void Dispose()
    {
        _stopping.Cancel();
        lock (_pipes)
        {
            foreach (var namedPipe in _pipes)
            {
                namedPipe.Dispose();
            }
            _pipes.Clear();
        }
        _stopping.Dispose();
    }
}
