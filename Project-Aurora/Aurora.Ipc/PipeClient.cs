using System.IO.Pipes;
using System.Security.Principal;
using System.Text;

namespace Aurora.Ipc;

public static class PipeClient
{
    public static async Task SendAsync(string pipeName, string command, int timeoutMilliseconds = 2000)
    {
        using var timeout = new CancellationTokenSource(timeoutMilliseconds);
        using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.Out,
            PipeOptions.Asynchronous, TokenImpersonationLevel.Identification);
        await pipe.ConnectAsync(timeoutMilliseconds, timeout.Token).ConfigureAwait(false);
        var message = Encoding.UTF8.GetBytes(command + "\n");
        await pipe.WriteAsync(message, timeout.Token).ConfigureAwait(false);
    }
}
