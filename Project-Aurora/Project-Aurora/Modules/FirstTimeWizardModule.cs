using System;
using System.Threading.Tasks;

namespace AuroraRgb.Modules;

public sealed class FirstTimeWizardModule(Func<Task> showSetup) : AuroraModule
{
    private readonly TaskCompletionSource<bool> _tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task<bool> AutoGsiValueTask => _tcs.Task;

    protected override async Task Initialize()
    {
        var autoGsiSetting = Global.Configuration.AutoInstallGsi;
        if (autoGsiSetting != null)
        {
            _tcs.SetResult(autoGsiSetting.Value);
            return;
        }
        
        await showSetup();

        _tcs.TrySetResult(Global.Configuration.AutoInstallGsi ?? false);
    }

    public override ValueTask DisposeAsync()
    {
        return ValueTask.CompletedTask;
    }
}
