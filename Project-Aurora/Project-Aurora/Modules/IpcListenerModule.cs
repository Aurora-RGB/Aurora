using System;
using System.Threading.Tasks;
using System.Windows;
using AuroraRgb.Modules.GameStateListen;

namespace AuroraRgb.Modules;

public sealed class IpcListenerModule(EventHandler<string> controlHandler) : AuroraModule
{
    private readonly TaskCompletionSource<IpcListener?> _taskSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private IpcListener? _listener;

    public Task<IpcListener?> IpcListener => _taskSource.Task;

    protected override Task Initialize()
    {
        _listener = new IpcListener();
        _listener.AuroraCommandReceived += controlHandler;
        try
        {
            _listener.Start(Global.Configuration.EnableIpcListener);
        }
        catch (Exception exc)
        {
            Global.logger.Error(exc, "Could not start an Aurora IPC pipe");
            MessageBox.Show($"An Aurora IPC pipe could not be created.\r\n{exc}");
        }

        _taskSource.SetResult(_listener);
        return Task.CompletedTask;
    }

    public override async ValueTask DisposeAsync()
    {
        if (_listener != null)
            await _listener.Stop();
    }
}
