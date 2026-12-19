using System;
using System.IO;
using System.Threading.Tasks;
using Aurora.Ipc;

namespace AuroraRgb.Utils;

internal static class TrayNotifications
{
    public static async Task ShowErrorAsync(string message)
    {
        try
        {
            await PipeClient.SendAsync(TrayIntegration.NotificationPipe,
                message.Replace('\r', ' ').Replace('\n', ' '), 500).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or TimeoutException or OperationCanceledException or UnauthorizedAccessException)
        {
            Global.logger.Debug(exception, "Could not notify the Aurora tray");
        }
    }
}
