using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Aurora.Ipc;

namespace AuroraRgb.Modules.GameStateListen;

public class IpcListener
{
    private bool _isRunning;

    public event EventHandler<string>? WrapperConnectionClosed;

    public event EventHandler<string>? AuroraCommandReceived;

    private NamedPipeServerStream? _ipcPipeStream;
    private readonly CancellationTokenSource _stop = new();
    private Task? _commandServer;

    private static NamedPipeServerStream CreatePipe(string pipeName)
    {
        var worldSid = new SecurityIdentifier(WellKnownSidType.WorldSid, null);
        var anonymousSid = new SecurityIdentifier(WellKnownSidType.AnonymousSid, null);

        var pipeSecurity = new PipeSecurity();
        pipeSecurity.AddAccessRule(new PipeAccessRule(worldSid,
            PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance,
            AccessControlType.Allow));
        pipeSecurity.AddAccessRule(new PipeAccessRule(anonymousSid,
            PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance,
            AccessControlType.Allow));

        return NamedPipeServerStreamAcl.Create(
            pipeName, PipeDirection.In,
            NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Message, PipeOptions.Asynchronous, 5 * 1024, 5 * 1024, pipeSecurity);
    }

    /// <summary>
    /// Starts listening for GameState requests
    /// </summary>
    public void Start(bool enableWrapper)
    {
        var commands = new NamedPipeServerStream(AuroraProtocol.AuroraPipe, PipeDirection.In, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        _commandServer = ReceiveAuroraCommands(commands, _stop.Token);

        if (enableWrapper)
        {
            _isRunning = true;
            BeginIpcServer();
        }
    }

    /// <summary>
    /// Stops listening for GameState requests
    /// </summary>
    public async Task Stop()
    {
        _isRunning = false;

        if (_ipcPipeStream != null)
        {
            _ipcPipeStream.Close();
            await _ipcPipeStream.DisposeAsync().AsTask();
            _ipcPipeStream = null;
        }

        await _stop.CancelAsync();
        if (_commandServer != null)
        {
            await _commandServer;
        }
        _stop.Dispose();
    }

    private void BeginIpcServer()
    {
        LfxState.IsWrapperConnected = false;
        LfxState.WrappedProcess = "";

        _ipcPipeStream = CreatePipe("Aurora\\server");
        _ipcPipeStream.BeginWaitForConnection(ReceiveGameState, null);
        Global.logger.Information("[IPCServer] Pipe created {PipeName}", _ipcPipeStream?.GetHashCode() ?? -1);
    }

    private void ReceiveGameState(IAsyncResult result)
    {
        if (!_isRunning || _ipcPipeStream == null)
        {
            return;
        }
        Global.logger.Information("[IPCServer] Pipe connection established");

        try
        {
            using var sr = new StreamReader(_ipcPipeStream);
            while (sr.ReadLine() is { } temp)
            {
                try
                {
                    var gameState = JsonSerializer.Deserialize<LfxData>(temp, LfxJsonSourceContext.Default.LfxData) ?? LfxData.Empty;
                    LfxState.SetGameState(gameState);

                    LfxState.IsWrapperConnected = true;
                    LfxState.WrappedProcess = LfxState.LastData.Provider.Name.ToLowerInvariant();
                }
                catch (Exception exc)
                {
                    Global.logger.Error(exc, "[IPCServer] ReceiveGameState Exception, ");
                    Global.logger.Information("[IPCServer] Received data that caused error:\n\r{Data}", temp);
                }
            }
        }
        finally
        {
            WrapperConnectionClosed?.Invoke(this, LfxState.WrappedProcess);
            LfxState.IsWrapperConnected = false;
            LfxState.WrappedProcess = "";
        }
        if (!_isRunning)
        {
            return;
        }
        //run in another thread to reset stack
        Task.Run(() =>
        {
            _ipcPipeStream = CreatePipe("Aurora\\server");
            _ipcPipeStream.BeginWaitForConnection(ReceiveGameState, null);
        });
    }

    private async Task ReceiveAuroraCommands(NamedPipeServerStream pipe, CancellationToken stop)
    {
        await using (pipe)
        {
            while (!stop.IsCancellationRequested)
            {
                var connected = false;
                try
                {
                    await pipe.WaitForConnectionAsync(stop).ConfigureAwait(false);
                    connected = true;
                    using var reader = new StreamReader(pipe, leaveOpen: true);
                    while (await reader.ReadLineAsync(stop).ConfigureAwait(false) is { } command)
                    {
                        try
                        {
                            Global.logger.Information("Received command: {Command}", command);
                            AuroraCommandReceived?.Invoke(this, command);
                        }
                        catch (Exception e)
                        {
                            Global.logger.Error(e, "Could not handle command {Command}", command);
                        }
                    }
                }
                catch (OperationCanceledException) when (stop.IsCancellationRequested)
                {
                    break;
                }
                catch (IOException e)
                {
                    Global.logger.Debug(e, "Aurora control pipe connection ended");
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
    }
}
